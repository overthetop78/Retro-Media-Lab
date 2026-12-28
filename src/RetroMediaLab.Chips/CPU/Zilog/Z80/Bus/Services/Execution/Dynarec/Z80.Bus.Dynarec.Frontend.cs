using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;
public sealed partial class CpuZ80
{
    private sealed unsafe partial class BusPortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly CpuZ80 _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private readonly Dictionary<ulong, HashSet<Dynarec.TranslationLocation>> _cached = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private int _cachedCount;
        private bool _running, _disposed;

        internal BusPortableFrontend(CpuZ80 cpu)
        {
            _cpu = cpu;
            cpu.ExportBusJit();
            try
            {
                _state = new((nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(cpu.BusJitWords)));
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                [
                    new(Z80BusCompilationConstants.DataSpace, Z80BusCompilationConstants.AddressBits, Z80BusCompilationConstants.PageShift),
                    new(Z80BusCompilationConstants.CodeSpace, Z80BusCompilationConstants.AddressBits, Z80BusCompilationConstants.PageShift),
                    .. Z80CompilationFlags.CreateLayouts(Z80BusCompilationConstants.FirstFlagsSpace)
                ]);
                Z80CompilationFlags.Map(_memory, Z80BusCompilationConstants.FirstFlagsSpace);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Z80BusCompilationConstants.AddressBits, 0), Z80BusCompilationConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Z80BusCompilationConstants.FrontendId),
            Z80BusCompilationConstants.FrontendRevision, Z80BusCompilationConstants.StateRevision,
            Z80BusCompilationConstants.HelperRevision);
        public int StateBytes => Z80BusCompilationConstants.StateBytes;
        internal bool IsRunning => _running;
        internal void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
        }
        private Dynarec.TranslationLocation StateLocation()
        {
            byte* state = (byte*)_state!.DangerousGetHandle();
            return new(_cpu.BusJitWords[(int)Z80BusCompilationConstants.Word.PC],
                *(ulong*)(state + Z80BusCompilationConstants.ModeOffset),
                *(ulong*)(state + Z80BusCompilationConstants.VariantOffset), 0);
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (location != StateLocation()) throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            Dynarec.IrRegion region = new BusInstructionEmitter(location).Compile();
            Track(location);
            return region;
        }
        // Recipes specialize sequencer state in the key, rather than a code
        // byte cached separately from that state.
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Z80BusCompilationConstants.CodeSpace && dependency.Length == 1;
        private void Track(Dynarec.TranslationLocation location)
        {
            if (_cached.TryGetValue(location.Pc, out var current) && current.Contains(location)) return;
            while (_cachedCount >= Z80BusCompilationConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
                if (!_cached.TryGetValue(oldest.Pc, out var previous) || !previous.Contains(oldest)) continue;
                _runtime!.Invalidate(Z80BusCompilationConstants.CodeSpace, oldest.Pc, 1);
                _cachedCount -= previous.Count;
                _cached.Remove(oldest.Pc);
            }
            if (!_cached.TryGetValue(location.Pc, out current)) _cached.Add(location.Pc, current = []);
            current.Add(location);
            _cacheOrder.Enqueue(location);
            _cachedCount++;
        }
        internal void Execute(Z80BusCompilationConstants.Point point)
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            _running = true;
            _cpu._busJitPoint = point;
            try
            {
                Dynarec.NativeExecutionResult result;
                try
                {
                    result = _runtime!.Run(_state!, StateBytes, _serviceOwner, _cpu.ExportBusJit(),
                        Z80BusCompilationConstants.ContinuationBudget, Z80BusCompilationConstants.ContinuationBudget,
                        Dynarec.FloatingEnvironment.Default);
                }
                finally
                {
                    _cpu.ImportBusJit();
                    GC.KeepAlive(this);
                }
                if (_cpu._busJitDisposePending) return;
                if (result.Reason != Dynarec.ExitReason.Stop || result.Executed != Z80BusCompilationConstants.ContinuationBudget ||
                    result.Remaining != 0 || result.Location != StateLocation() ||
                    _cpu._busJitPoint != Z80BusCompilationConstants.Point.Complete)
                    throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
            finally
            {
                _cpu._busJitPoint = Z80BusCompilationConstants.Point.None;
                _running = false;
                _cpu.TryCompleteBusJitDisposal();
            }
        }
        internal void Invalidate()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            foreach (ulong address in _cached.Keys.ToArray())
                _runtime!.Invalidate(Z80BusCompilationConstants.CodeSpace, address, 1);
            _cached.Clear(); _cacheOrder.Clear(); _cachedCount = 0;
        }
        internal void RequestStop()
        {
            EnsureOwner();
            _runtime?.Signal(Dynarec.Pending.Stop);
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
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
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state); _state = null;
                _cached.Clear(); _cacheOrder.Clear(); _cachedCount = 0;
                _disposed = true;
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
            internal ServiceOwner(BusPortableFrontend frontend) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(frontend, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
