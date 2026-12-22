using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly Arm7Di _cpu;
        private ServiceOwner? _serviceOwner;
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
            new Guid(Arm7DiCompilationConstants.FrontendId), Arm7DiCompilationConstants.FrontendRevision,
            Arm7DiCompilationConstants.StateRevision, Arm7DiCompilationConstants.HelperRevision);
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _disposed;
        private bool _invalidatePending;
        private BorrowedCode? _code;

        internal PortableFrontend(Arm7Di cpu)
        {
            _cpu = cpu;
            try
            {
                _state = new((nint)_cpu.RegisterAddress);
                _serviceOwner = new(this);
                _execution = new();
                // Code is checked before execution. RAM data uses the existing native
                // memory path; unmapped register addresses retain their typed services.
                int ramBits = System.Numerics.BitOperations.Log2(_cpu._aica.Port.RamMask + 1);
                _memory = new(_execution,
                [
                    new(Arm7DiCompilationConstants.GuestMemorySpace, Arm7DiCompilationConstants.GuestAddressBits,
                        Arm7DiCompilationConstants.MemoryPageShift),
                    new(Arm7DiCompilationConstants.DataMemorySpace, Arm7DiCompilationConstants.GuestAddressBits,
                        Arm7DiCompilationConstants.MemoryPageShift),
                    new(Arm7DiCompilationConstants.DataReadSpace, ramBits, ramBits)
                ]);
                _code = new BorrowedCode((nint)_cpu._aica.Port.Ram, checked((int)(_cpu._aica.Port.RamMask + 1)));
                for (int offset = 0; offset < _code.GetSpan().Length; offset += 1 << Arm7DiCompilationConstants.MemoryPageShift)
                    _memory.MapRom(Arm7DiCompilationConstants.GuestMemorySpace, (ulong)offset,
                        _code.Memory.Slice(offset, Math.Min(1 << Arm7DiCompilationConstants.MemoryPageShift, _code.GetSpan().Length - offset)));
                _memory.MapRom(Arm7DiCompilationConstants.DataReadSpace, 0, _code.Memory);
                int pageBytes = 1 << Arm7DiCompilationConstants.MemoryPageShift;
                for (uint address = 0; address < Arm7DiCompilationConstants.RamWindowBytes; address += (uint)pageBytes)
                {
                    int offset = checked((int)(address & _cpu._aica.Port.RamMask));
                    _memory.MapRam(Arm7DiCompilationConstants.DataMemorySpace, address,
                        _code.Memory.Slice(offset, Math.Min(pageBytes, _code.GetSpan().Length - offset)));
                }
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Arm7DiCompilationConstants.GuestAddressBits, 0), Arm7DiCompilationConstants.ArenaBytes, false, false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            _running = true;
        }
        internal void EndBatch() => _running = false;
        internal void Invalidate()
        {
            EnsureOwner();
            if (_running) _invalidatePending = true;
            else _runtime!.Invalidate(Arm7DiCompilationConstants.GuestMemorySpace, 0, Arm7DiCompilationConstants.GuestAddressSpan);
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        public Dynarec.TranslationIdentity Identity => FrontendIdentity;
        public int StateBytes => Arm7DiCompilationConstants.StateBytes;
        public Dynarec.ExecutionTimingModel TimingModel => Dynarec.ExecutionTimingModel.GuestCounter;
        public Dynarec.IrRegion Translate(
            Dynarec.TranslationLocation location,
            Dynarec.GuestMemory memory)
        {
            Dynarec.TranslationLocation current = _cpu.GetPortableKey();
            if (location != current ||
                location.MemoryView != 0 || location.Continuation != 0 ||
                (Arm7DiCompilationConstants.Point)
                    (location.Mode & Arm7DiCompilationConstants.PointMask) !=
                    Arm7DiCompilationConstants.Point.Execute)
            {
                throw new InvalidOperationException(
                    $"{Arm7DiCompilationConstants.StateError} " +
                    $"Requested={location.Pc:X}/{location.Mode:X}/{location.Variant:X}/{location.MemoryView:X}/{location.Continuation:X}; " +
                    $"Current={current.Pc:X}/{current.Mode:X}/{current.Variant:X}/{current.MemoryView:X}/{current.Continuation:X}");
            }

            var opcodes = new List<uint>(Arm7DiCompilationConstants.BlockInstructions);
            for (int i = 0; i < Arm7DiCompilationConstants.BlockInstructions; i++)
            {
                uint address = unchecked((uint)location.Pc +
                    (uint)(i * Arm7DiCompilationConstants.InstructionBytes));
                if (i != 0 && _runtime!.HasEntry(
                    new(address, location.Mode, location.Variant, 0)))
                    break;

                uint opcode = _cpu.CPUReadMemoryQuick(address);
                opcodes.Add(opcode);
                uint group = (opcode >> 25) & 7;
                bool store =
                    ((opcode & 0x0C100000u) == 0x04000000u) ||
                    ((opcode & 0x0E100000u) == 0x08000000u) ||
                    ((opcode & 0x0FB00FF0u) == 0x01000090u);

                if (store || group >= 4 || ((opcode >> 12) & 15) == 15 ||
                    (opcode & 0x0F900000u) == 0x01000000u)
                    break;
            }
            return new PortableInstructionEmitter(
                location, opcodes.ToArray(), _cpu._aica.Port.RamMask).Compile();
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Arm7DiCompilationConstants.GuestMemorySpace &&
                dependency.Address <= uint.MaxValue &&
                dependency.Length == Arm7DiCompilationConstants.InstructionBytes &&
                dependency.Generation == _cpu.CPUReadMemoryQuick((uint)dependency.Address);

        internal void ExecuteBody(uint address)
        {
            EnsureOwner();
            if (!_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            _cpu.PortableWord(Arm7DiCompilationConstants.FetchWord) = address;
            _cpu.PortableWord(Arm7DiCompilationConstants.PointWord) = (uint)Arm7DiCompilationConstants.Point.Execute;
            try
            {
                while (!_cpu._portableTermPending)
                {
                    Dynarec.TranslationLocation location = _cpu.GetPortableKey();
                    Dynarec.NativeExecutionResult result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                        location, Dynarec.FloatingEnvironment.Default);
                    if (_cpu._portableTermPending) return;
                    if (result.Reason == Dynarec.ExitReason.Invalidated)
                    {
                        _runtime.Invalidate(Arm7DiCompilationConstants.GuestMemorySpace,
                            _cpu.PortableWord(Arm7DiCompilationConstants.FetchWord) & _cpu._aica.Port.RamMask,
                            Arm7DiCompilationConstants.InstructionBytes);
                        continue;
                    }
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Executed == 0 ||
                        result.Location != _cpu.GetPortableKey() ||
                        (Arm7DiCompilationConstants.Point)_cpu.PortableWord(Arm7DiCompilationConstants.PointWord) != Arm7DiCompilationConstants.Point.Complete)
                        throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
                    break;
                }
                if (_invalidatePending)
                {
                    _runtime!.Invalidate(Arm7DiCompilationConstants.GuestMemorySpace, 0, Arm7DiCompilationConstants.GuestAddressSpan);
                    _invalidatePending = false;
                }
            }
            finally
            {
                _cpu.PortableWord(Arm7DiCompilationConstants.PointWord) = (uint)Arm7DiCompilationConstants.Point.None;
                GC.KeepAlive(this);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                if (_code is not null) ((IDisposable)_code).Dispose();
                _code = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
            }
            finally
            {
                try { Release(_serviceOwner); _serviceOwner = null; }
                finally { Release(_state); _state = null; _disposed = true; }
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }

        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free();
                handle = 0;
                return true;
            }
        }

        // RegisterStorage is pinned and owned by the containing AICA module.
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true) => SetHandle(address);
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle() { handle = 0; return true; }
        }
    }
}
