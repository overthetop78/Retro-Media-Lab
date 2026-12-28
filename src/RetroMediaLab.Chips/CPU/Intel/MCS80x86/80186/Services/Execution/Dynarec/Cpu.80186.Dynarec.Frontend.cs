using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;
public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly Cpu80186 _cpu;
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
        private long _stepStart, _targetCycles;
        private bool _clocksPending;

        internal PortableFrontend(Cpu80186 cpu)
        {
            _cpu = cpu;
            cpu.ExportPortable80186();
            cpu._portable80186FetchHistory ??= new byte[Cpu80186CompilationConstants.FetchHistoryCapacity];
            try
            {
                _state = new((nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(cpu.Portable80186Words)));
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                [
                    new(Cpu80186CompilationConstants.DataSpace, Cpu80186CompilationConstants.GuestAddressBits,
                        Cpu80186CompilationConstants.PageShift),
                    new(Cpu80186CompilationConstants.CodeSpace, Cpu80186CompilationConstants.DispatchAddressBits,
                        Cpu80186CompilationConstants.PageShift)
                ]);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Cpu80186CompilationConstants.DispatchAddressBits, 0), Cpu80186CompilationConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Cpu80186CompilationConstants.FrontendId),
            Cpu80186CompilationConstants.FrontendRevision, Cpu80186CompilationConstants.StateRevision,
            Cpu80186CompilationConstants.HelperRevision);
        public int StateBytes => Cpu80186CompilationConstants.StateBytes;
        internal bool IsRunning => _running;
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
        }
        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (location != _cpu.PublishPortable80186Location()) throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
            Dynarec.IrRegion region = CompileContinuation(location);
            Track(location);
            return region;
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Cpu80186CompilationConstants.CodeSpace && dependency.Length == 1;
        private void Track(Dynarec.TranslationLocation location)
        {
            if (_cached.TryGetValue(location.Pc, out var current) && current.Contains(location)) return;
            while (_cachedCount >= Cpu80186CompilationConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
                if (!_cached.TryGetValue(oldest.Pc, out var previous) || !previous.Contains(oldest)) continue;
                _runtime!.Invalidate(Cpu80186CompilationConstants.CodeSpace, oldest.Pc, 1);
                _cachedCount -= previous.Count;
                _cached.Remove(oldest.Pc);
            }
            if (!_cached.TryGetValue(location.Pc, out current)) _cached.Add(location.Pc, current = []);
            current.Add(location);
            _cacheOrder.Enqueue(location);
            _cachedCount++;
        }
        internal void RunInstruction(long targetCycles)
        {
            AssertCanDispose();
            _targetCycles = targetCycles;
            _stepStart = _cpu.Cycles;
            _clocksPending = true;
            _running = true;
            try
            {
                Dynarec.NativeExecutionResult result;
                try
                {
                    result = _runtime!.Run(_state!, StateBytes, _serviceOwner, _cpu.ExportPortable80186(),
                        (ulong)long.MaxValue, (ulong)long.MaxValue, Dynarec.FloatingEnvironment.Default);
                }
                finally
                {
                    _cpu.ImportPortable80186();
                    GC.KeepAlive(this);
                }
                if (result.Reason != Dynarec.ExitReason.Stop || result.Location != _cpu.PublishPortable80186Location())
                    throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
            }
            finally
            {
                _cpu._portable80186Replay = false;
                _cpu.AbandonPortable80186();
                _running = false;
            }
            if (_clocksPending) _cpu.CompleteStep(_stepStart);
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
            internal ServiceOwner(PortableFrontend frontend) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(frontend, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
