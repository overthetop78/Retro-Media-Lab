using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
public partial class Cpu6502
{
    private bool _portableInterpreting;
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly Cpu6502 _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private readonly uint[] _metadata;
        private BorrowedState? _state;
        private BorrowedMemory? _metadataView;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private Func<bool>? _canContinue;
        private readonly Dictionary<ulong, HashSet<Dynarec.TranslationLocation>> _cached = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private int _cachedCount;
        private bool _running;
        private bool _disposed;

        internal PortableFrontend(Cpu6502 cpu)
        {
            _cpu = cpu;
            _metadata = cpu.cmos ? PortableDecode.Cmos : PortableDecode.Nmos;
            cpu.ExportPortable6502();
            try
            {
                _state = new((nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(cpu.PortableWords)));
                _metadataView = new((nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_metadata)),
                    checked(_metadata.Length * sizeof(uint)));
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                [
                    new(Cpu6502CompilationConstants.MetadataSpace, Cpu6502CompilationConstants.MetadataAddressBits,
                        Cpu6502CompilationConstants.MetadataAddressBits),
                    new(Cpu6502CompilationConstants.DirectReadSpace, Cpu6502CompilationConstants.DirectAddressBits,
                        Cpu6502CompilationConstants.DirectPageShift),
                    new(Cpu6502CompilationConstants.CodeSpace, Cpu6502CompilationConstants.DirectAddressBits,
                        Cpu6502CompilationConstants.DirectPageShift)
                ]);
                _memory.MapRom(Cpu6502CompilationConstants.MetadataSpace, 0, _metadataView.Memory);
                AttachDirectReads(_memory);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Cpu6502CompilationConstants.DirectAddressBits, 0),
                    Cpu6502CompilationConstants.ArenaBytes, false, false);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Cpu6502CompilationConstants.FrontendId),
            Cpu6502CompilationConstants.FrontendRevision, Cpu6502CompilationConstants.StateRevision,
            Cpu6502CompilationConstants.HelperRevision);
        public int StateBytes => Cpu6502CompilationConstants.StateBytes;
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
        }
        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
        }
        private Dynarec.TranslationLocation StateLocation()
        {
            uint[] words = _cpu.PortableWords;
            ulong mode = words[(int)Cpu6502CompilationConstants.Word.ModeLow]
                | ((ulong)words[(int)Cpu6502CompilationConstants.Word.ModeHigh] << Cpu6502CompilationConstants.StateWordBits);
            ulong variant = words[(int)Cpu6502CompilationConstants.Word.VariantLow]
                | ((ulong)words[(int)Cpu6502CompilationConstants.Word.VariantHigh] << Cpu6502CompilationConstants.StateWordBits);
            ulong pc = ((mode >> Cpu6502CompilationConstants.PhaseKeyShift)
                & Cpu6502CompilationConstants.ByteMask) == (uint)Phase.Opcode
                ? words[(int)Cpu6502CompilationConstants.Word.Pc]
                : Cpu6502CompilationConstants.PhaseRecipeKeyPc;
            return new(pc, mode, variant, 0);
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (location != StateLocation()) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
            Dynarec.IrRegion region = CaptureInstructions(location);
            Track(location);
            return region;
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Cpu6502CompilationConstants.CodeSpace && dependency.Length == 1
                && dependency.Address <= ushort.MaxValue
                && (dependency.Generation == Cpu6502CompilationConstants.PhaseDependencyGeneration
                    || _cpu.bus.TryReadCode((ushort)dependency.Address, out byte opcode)
                        && opcode == dependency.Generation);
        private void Track(Dynarec.TranslationLocation location)
        {
            if (_cached.TryGetValue(location.Pc, out var current) && current.Contains(location)) return;
            while (_cachedCount >= Cpu6502CompilationConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                if (!_cached.TryGetValue(oldest.Pc, out var previous) || !previous.Contains(oldest)) continue;
                _runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, oldest.Pc, 1);
                _cachedCount -= previous.Count;
                _cached.Remove(oldest.Pc);
            }
            if (!_cached.TryGetValue(location.Pc, out current)) _cached.Add(location.Pc, current = []);
            current.Add(location);
            _cacheOrder.Enqueue(location);
            _cachedCount++;
        }
        private void InterpretInstruction()
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticInstructionInProgress = false;
#endif
            _cpu._portableInterpreting = true;
            try
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.ClockCmos();
                    else _cpu.ClockNmos();
                }
                else if (_cpu._portableAtomicInstructions) _cpu.Step();
                else _cpu.Clock();
            }
            finally
            {
                _cpu._portableInterpreting = false;
                _cpu.ExportPortable6502();
            }
        }
        private Dynarec.ExitReason Execute()
        {
            if (_cpu._portableAtomicInstructions)
            {
                int rejoined = 0;
                while (rejoined < Cpu6502CompilationConstants.MaximumBlockInstructions
                    && _cpu.AtInstructionBoundary && _cpu.CanDeferReadCycles
                    && !_instructionBlockStarts.Contains(_cpu._pc)
                    && _directInstructionCoverage.Contains(_cpu._pc))
                {
                    if (_canContinue?.Invoke() != true) return Dynarec.ExitReason.Stop;
                    InterpretInstruction();
                    rejoined++;
                }
                if (rejoined != 0 && _canContinue?.Invoke() != true)
                    return Dynarec.ExitReason.Stop;
            }
            Dynarec.NativeExecutionResult result;
            try
            {
                result = _runtime!.Run(_state!, StateBytes, _serviceOwner, _cpu.ExportPortable6502(),
                    (ulong)long.MaxValue, (ulong)long.MaxValue, Dynarec.FloatingEnvironment.Default);
            }
            finally
            {
                _cpu.ImportPortable6502();
                GC.KeepAlive(this);
            }
            if (result.Reason == Dynarec.ExitReason.Service && _directReadUnavailable)
            {
                _directReadUnavailable = false;
                InterpretInstruction();
                return _cpu._portableSinglePhase ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.None;
            }
            if (result.Reason == Dynarec.ExitReason.Unsupported)
            {
                InterpretInstruction();
                return _cpu._portableSinglePhase ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.None;
            }
            if (result.Reason == Dynarec.ExitReason.Interrupt)
            {
                PreparePhase();
                _cpu.ExportPortable6502();
                return Dynarec.ExitReason.None;
            }
            if (result.Reason is not (Dynarec.ExitReason.None or Dynarec.ExitReason.Stop
                or Dynarec.ExitReason.Budget or Dynarec.ExitReason.Invalidated))
                throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
            return result.Reason;
        }
        internal void RunOnePhase()
        {
            AssertCanDispose();
            _running = true;
            _cpu._portableSinglePhase = true;
            try
            {
                while (Execute() != Dynarec.ExitReason.Stop) { }
            }
            finally
            {
                _cpu._portableSinglePhase = false;
                _running = false;
            }
        }
        internal void RunWhile(Func<bool> canContinue, bool atomicInstructions = false)
        {
            AssertCanDispose();
            ArgumentNullException.ThrowIfNull(canContinue);
            _cpu.RequireCycleBoundary();
            _running = true;
            _canContinue = canContinue;
            _cpu._portableAtomicInstructions = atomicInstructions;
            try
            {
                while (canContinue())
                    if (Execute() == Dynarec.ExitReason.Stop) return;
            }
            finally
            {
                try { _cpu.FinishPortableClock(); }
                finally
                {
                    _canContinue = null;
                    _cpu._portableAtomicInstructions = false;
                    _running = false;
                }
            }
        }
        internal void Invalidate()
        {
            AssertCanDispose();
            _instructionBlockStarts.Clear();
            _directInstructionCoverage.Clear();
            _preciseReadAddresses.Clear();
            foreach (ulong address in _cached.Keys.ToArray())
                _runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, address, 1);
            _cached.Clear(); _cacheOrder.Clear(); _cachedCount = 0;
        }
        public void Dispose()
        {
            if (_disposed) return;
            AssertCanDispose();
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
            }
            finally
            {
                try { _cpu.FinishPortableClock(); }
                catch (Exception error) { failure = error; }
                try { ReleaseDirectReads(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
                Release(_metadataView); _metadataView = null;
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state); _state = null;
                _canContinue = null;
                _disposed = true;
                GC.KeepAlive(_metadata);
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
        private sealed class BorrowedState(nint address) : SafeHandle(address, true)
        {
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend frontend) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(frontend, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
