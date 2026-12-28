using System.Diagnostics;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IM68000NativeServices, IDisposable
    {
        private readonly Cpu68000<TBus> _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private StateHandle? _stateHandle;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _executingNative;
        private bool _disposed;
        private bool _profiling;
        private readonly HashSet<Dynarec.TranslationLocation> _cached = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private readonly HashSet<Dynarec.TranslationLocation> _pendingTranslations = [];
        private readonly HashSet<Dynarec.TranslationLocation> _delayedKeys = [];
        private readonly ulong _initialEntries;
        private long _installations;
        private long _retirements;
        private long _totalTicks;
        private long _compilationTicks;
        private long _executionTicks;
        private readonly HashSet<ulong> _buildAddresses = [];
        internal long ColdExecutions { get; private set; }
        internal long ColdTicks { get; private set; }
        internal long DelayedColdExecutions { get; private set; }
        internal long DelayedEntries { get; private set; }
        internal long DelayedInstallations { get; private set; }

        internal PortableFrontend(Cpu68000<TBus> cpu)
        {
            _cpu = cpu;
            _profiling = cpu._portableProfiling;
            _initialEntries = NativeEntries;
            try
            {
                _stateHandle = new(cpu.JitStatePointer);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution, Layouts);
                if (!cpu._useNativeGuestRegisters) MapRegisterWindow(_memory);
                if (cpu._bus is ICpu68000VersionedCodeBus)
                    _memory.MapRom(M68000NativeConstants.DecodeSpace, 0,
                        Cpu68000<ICpu68000Bus>.InstructionDispatch.Groups);
                _services = M68000NativeServices.Create();
                _runtime = new(_execution, _memory, _services, this,
                    new TimedBackend(this, Dynarec.CreateBackend()),
                    Dynarec.DispatchGeometry.Indexed(M68000InstructionMetadata.GroupCount, M68000NativeConstants.InstructionAlignmentShift),
                    M68000NativeConstants.ArenaBytes, false, false,
                    boundState: _stateHandle, boundServiceOwner: _serviceOwner);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(M68000NativeConstants.FrontendId),
            M68000NativeConstants.FrontendRevision, M68000NativeConstants.StateRevision,
            M68000NativeConstants.HelperRevision);
        public int StateBytes => _cpu.JitStateBytes;
        private ulong NativeEntries => *(ulong*)((byte*)_cpu.JitStatePointer + M68000NativeConstants.NativeEntriesOffset);
        internal bool IsRunning => _running;
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(M68000NativeConstants.StateError);
        }
        internal void EnsureIdle()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(M68000NativeConstants.StateError);
        }
        internal int DelayedCachedCount => _delayedKeys.Count(key => _cached.Contains(key));
        internal NativeDiagnostics Diagnostics => new(
            unchecked((long)(NativeEntries - _initialEntries)), _installations, _retirements,
            _cached.Count, _totalTicks, _compilationTicks, _executionTicks, _buildAddresses.Count);
        internal void EnableTiming(bool enabled)
        {
            EnsureIdle();
            _profiling = enabled;
            ColdTicks = _totalTicks = _compilationTicks = _executionTicks = 0;
            _buildAddresses.Clear();
        }
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (location != _cpu.GetJitKey()) throw new InvalidOperationException(M68000NativeConstants.StateError);
            long started = _profiling ? Stopwatch.GetTimestamp() : 0;
            try
            {
                Dynarec.IrRegion region = new PortableInstructionEmitter(_cpu, location).Compile();
                ReserveTranslation(location);
                if (_profiling) _buildAddresses.Add(_cpu.REG_PC);
                _pendingTranslations.Add(location);
                return region;
            }
            finally { if (_profiling) _compilationTicks += Stopwatch.GetTimestamp() - started; }
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == M68000NativeConstants.CodeSpace && dependency.Length == sizeof(ushort)
                && dependency.Address == _cpu.HandlerAddress
                && dependency.Generation == InstructionMap[(int)_cpu.REG_IR];
        private void RetireAddress(ulong address)
        {
            _runtime!.Invalidate(M68000NativeConstants.CodeSpace, address, sizeof(ushort));
            int retired = _cached.RemoveWhere(key => key.Pc == address);
            _retirements += retired;
            _delayedKeys.RemoveWhere(key => key.Pc == address);
        }
        private void ReserveTranslation(Dynarec.TranslationLocation location)
        {
            if (_cached.Contains(location)) RetireAddress(location.Pc);
            while (_cached.Count + _pendingTranslations.Count >= M68000NativeConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(M68000NativeConstants.StateError);
                if (_cached.Contains(oldest)) RetireAddress(oldest.Pc);
            }
        }
        private void ConfirmTranslations(bool delayed)
        {
            foreach (var location in _pendingTranslations)
            {
                _cached.Add(location);
                _cacheOrder.Enqueue(location);
                _installations++;
                if (delayed) DelayedInstallations++;
            }
            _pendingTranslations.Clear();
        }
        internal void Invalidate()
        {
            EnsureIdle();
            foreach (ulong address in _cached.Select(key => key.Pc).Distinct().ToArray()) RetireAddress(address);
            _cacheOrder.Clear();
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
        private uint _deadline;

        internal void ExecuteSlice(uint deadline)
        {
            EnsureIdle();
            // The delayed IRQ entry fetches exactly one instruction. Normal
            // execution is bounded independently by actual board clocks.
            _deadline = deadline;
            uint now = unchecked((uint)_cpu._state.cycles);
            ulong budget = deadline > now ? deadline - now : M68000NativeConstants.BodyBudget;
            _running = true;
            bool delayed = _cpu._irqLatency;
            ulong entries = NativeEntries;
            _cpu.JitScratch(M68000NativeConstants.Temporary.Deadline) = deadline;
            // Each body consumes exactly one unit. A slice spans at most uint.MaxValue entries.
            _cpu.JitScratch(M68000NativeConstants.Temporary.FinalEntry) = unchecked((uint)(entries + budget));
            long started = _profiling ? Stopwatch.GetTimestamp() : 0;
            var location = _cpu.GetJitKey();
            try
            {
                RefreshWindows();
                long compilationBefore = _compilationTicks;
                long runStarted = _profiling ? Stopwatch.GetTimestamp() : 0;
                Dynarec.NativeExecutionResult result;
                _executingNative = true;
                try
                {
                    result = _runtime!.Run(_stateHandle!, StateBytes, _serviceOwner, location,
                        budget, budget,
                        Dynarec.FloatingEnvironment.Default);
                }
                finally
                {
                    _executingNative = false;
                    if (_profiling) _executionTicks += Math.Max(0,
                        Stopwatch.GetTimestamp() - runStarted - (_compilationTicks - compilationBefore));
                    GC.KeepAlive(this);
                }
                ConfirmTranslations(delayed);
                ThrowDeferredAddressFault();
                if (_cpu._portableDisposePending) return;
                if (result.Reason == Dynarec.ExitReason.Service) HandleFault();
                else if (result.Reason != Dynarec.ExitReason.Stop || result.Executed == 0
                    || result.Executed + result.Remaining != budget || result.Location != _cpu.GetJitKey())
                    throw new InvalidOperationException(M68000NativeConstants.StateError);
                if ((M68000NativeConstants.Point)_cpu.JitScratch(M68000NativeConstants.Temporary.Point)
                    != M68000NativeConstants.Point.Complete)
                    throw new InvalidOperationException(M68000NativeConstants.StateError);
                if (_profiling && NativeEntries != entries) _cpu._portableBoundaryExits++;
                if (delayed && _cached.Contains(location)) _delayedKeys.Add(location);
                RefreshWindows();
            }
            finally
            {
                try
                {
                    foreach (var pending in _pendingTranslations.ToArray()) RetireAddress(pending.Pc);
                    _pendingTranslations.Clear();
                }
                finally
                {
                    if (delayed) DelayedEntries += unchecked((long)(NativeEntries - entries));
                    if (_profiling) _totalTicks += Stopwatch.GetTimestamp() - started;
                    _running = false;
                    GC.KeepAlive(this);
                }
            }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
            Exception? failure = null;
            try
            {
                if (_runtime is not null) _cpu.CapturePortableDiagnostics(this);
            }
            finally
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
                Array.Clear(_banks);
                Release(_registerView); _registerView = null;
                Release(_serviceOwner); _serviceOwner = null;
                Release(_stateHandle); _stateHandle = null;
                _cached.Clear(); _cacheOrder.Clear(); _delayedKeys.Clear(); _pendingTranslations.Clear();
                _disposed = true;
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }
        private sealed class StateHandle(nint address) : SafeHandle(address, true)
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
        // Compilation time is measured independently. Execution ticks include
        // native execution, services and the runtime dispatch around that call.
        private sealed class TimedBackend(PortableFrontend owner, Dynarec.INativeBackend backend) : Dynarec.INativeBackend
        {
            public Dynarec.HostTarget Target => backend.Target;
            public Dynarec.NativeImage CreateEntry(Dynarec.HostLayout layout) => backend.CreateEntry(layout);
            public Dynarec.NativeImage CreateMissing(Dynarec.HostLayout layout, Dynarec.NativeImage entry)
                => backend.CreateMissing(layout, entry);
            public Dynarec.CompiledRegionImage Compile(Dynarec.IrRegion region, Dynarec.HostLayout layout,
                Dynarec.GuestMemoryLayout memory, Dynarec.ServiceSet services,
                Dynarec.DispatchGeometry dispatch, Dynarec.NativeImage entry)
            {
                long started = owner._profiling ? Stopwatch.GetTimestamp() : 0;
                try { return backend.Compile(region, layout, memory, services, dispatch, entry); }
                finally { if (owner._profiling) owner._compilationTicks += Stopwatch.GetTimestamp() - started; }
            }
            public Dynarec.PublishedImage Publish(Dynarec.CodeArena.ArenaOwner arena,
                Dynarec.NativeImage image, int spillBytes, Dynarec.ServiceSet? services)
            {
                long started = owner._profiling ? Stopwatch.GetTimestamp() : 0;
                try { return backend.Publish(arena, image, spillBytes, services); }
                finally { if (owner._profiling) owner._compilationTicks += Stopwatch.GetTimestamp() - started; }
            }
        }
    }
}
