using System.Diagnostics;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly CpuZ80<TBus> _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private readonly HashSet<Dynarec.TranslationLocation> _cached = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private readonly HashSet<ulong> _buildAddresses = [];
        private ulong _entries;
        private bool _running, _disposed, _profiling;
        private long _builds, _retirements, _totalTicks, _compilationTicks, _executionTicks;
        private ulong _compilingAddress;

        internal PortableFrontend(CpuZ80<TBus> cpu, nint address)
        {
            _cpu = cpu;
            _profiling = cpu._portableProfiling;
            try
            {
                _state = new(address);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution, Layouts);
                MapFlagsTables(_memory);
                RefreshWindows();
                _services = Z80InstructionNativeServices.Create();
                _runtime = new(_execution, _memory, _services, this, new TimedBackend(this, Dynarec.CreateBackend()),
                    new(Z80InstructionCompilationConstants.StateBits, 0), Z80InstructionCompilationConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch { Dispose(); throw; }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Z80InstructionCompilationConstants.FrontendId),
            Z80InstructionCompilationConstants.FrontendRevision, Z80InstructionCompilationConstants.StateRevision,
            Z80InstructionCompilationConstants.HelperRevision);
        public int StateBytes => Z80InstructionCompilationConstants.StateBytes;
        internal bool IsRunning => _running;

        internal IReadOnlyDictionary<string, ulong>? SnapshotCounters()
        {
#if RML_DYNAREC_COUNTERS
            if (_runtime?.SnapshotCounters() is { } counters)
                return new Dictionary<string, ulong>(counters)
                {
                    ["CompletedInstructions"] = _cpu._executionState.CompletedInstructions
                };
#endif
            return null;
        }
        internal NativeDiagnostics Diagnostics => new(unchecked((long)_entries),
            _builds, _retirements, _cached.Count, _totalTicks, _compilationTicks, _executionTicks, _buildAddresses.Count);
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
        }
        internal void AssertCanDispose()
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
        }
        internal void EnableTiming(bool enabled)
        {
            AssertCanDispose();
            _profiling = enabled;
            _totalTicks = _compilationTicks = _executionTicks = 0;
            _buildAddresses.Clear();
        }
        private Dynarec.TranslationLocation StateLocation()
            => new(unchecked((uint)_cpu.PCD), _cpu.PortableMode, _cpu.PortableVariant, 0);
        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            Dynarec.TranslationLocation actual = StateLocation();
            if (location != actual)
                throw new InvalidOperationException(
                    $"{Z80InstructionCompilationConstants.StateError} Requested={location.Pc:X}/{location.Mode:X}/{location.Variant:X}/{location.MemoryView:X}/{location.Continuation:X}; State={actual.Pc:X}/{actual.Mode:X}/{actual.Variant:X}/{actual.MemoryView:X}/{actual.Continuation:X}");
            long started = _profiling ? Stopwatch.GetTimestamp() : 0;
            try
            {
                Dynarec.IrRegion region = CompileContinuation(location);
                Track(location);
                _compilingAddress = location.Pc;
                return region;
            }
            finally { if (_profiling) _compilationTicks += Stopwatch.GetTimestamp() - started; }
        }
        // Each recipe specializes the page/opcode carried in its key. It does
        // not cache a fetched instruction byte independently of that key.
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Z80InstructionCompilationConstants.CodeSpace && dependency.Length == 1;
        private void Track(Dynarec.TranslationLocation location)
        {
            if (_cached.Contains(location)) return;
            while (_cached.Count >= Z80InstructionCompilationConstants.MaximumBindings)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                if (!_cached.Contains(oldest)) continue;
                RetireAddress(oldest.Pc);
            }
            _cached.Add(location);
            _cacheOrder.Enqueue(location);
        }
        private void RetireAddress(ulong address)
        {
            _runtime!.Invalidate(Z80InstructionCompilationConstants.CodeSpace, address, 1);
            _retirements += _cached.RemoveWhere(location => location.Pc == address);
        }
        private void ClearBindings()
        {
            foreach (ulong address in _cached.Select(location => location.Pc).Distinct().ToArray())
                RetireAddress(address);
            _cacheOrder.Clear();
        }
        internal void Run(uint target, nint address)
        {
            AssertCanDispose();
            _running = true;
            _state!.Bind(address);
            _cpu._executionState.Target = target;
            long started = _profiling ? Stopwatch.GetTimestamp() : 0;
            try
            {
                while (_cpu.Cycles < target && !_cpu._portableDisposePending)
                {
                    RefreshWindows();
                    long compilationBefore = _compilationTicks;
                    long runStarted = _profiling ? Stopwatch.GetTimestamp() : 0;
                    Dynarec.NativeExecutionResult result;
                    _executingNative = true;
                    try
                    {
                        result = _runtime!.Run(_state, StateBytes, _serviceOwner, _cpu.UpdateExecutionLocation(),
                            (ulong)long.MaxValue, (ulong)long.MaxValue, Dynarec.FloatingEnvironment.Default);
                    }
                    finally
                    {
                        _executingNative = false;
                        if (_profiling) _executionTicks += Math.Max(0,
                            Stopwatch.GetTimestamp() - runStarted - (_compilationTicks - compilationBefore));
                        GC.KeepAlive(this);
                    }
                    // Une unité par continuation exécutée, y compris les sorties anticipées.
                    _entries += result.Executed / Z80InstructionCompilationConstants.ContinuationBudget;
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Location != StateLocation())
                        throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                }
            }
            catch
            {
                ClearBindings();
                throw;
            }
            finally
            {
                _state.Bind(0);
                _cpu.AbandonPortable();
                try { ReleaseRetiredWindows(); }
                finally
                {
                    if (_profiling) _totalTicks += Stopwatch.GetTimestamp() - started;
                    _running = false;
                    if (_cpu._portableDisposePending) _cpu.CompletePortableDisposal();
                }
            }
        }
        internal void RequestDisposal()
        {
            EnsureOwner();
            _cpu._portableDisposePending = true;
            // Finish the current instruction and stop at its next boundary.
            _cpu._executionState.Target = _cpu.Cycles;
        }
        public void Dispose()
        {
            if (_disposed) return;
            AssertCanDispose();
            Exception? failure = null;
            try
            {
                if (_runtime is not null) _cpu._portableFinalDiagnostics = Diagnostics with { Cached = 0 };
            }
            finally
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
                try { ReleaseWindows(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
                Release(_serviceOwner); _serviceOwner = null;
                Release(_state); _state = null;
                _cached.Clear(); _cacheOrder.Clear();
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
            internal void Bind(nint value) => SetHandle(value);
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
        // Execution time includes runtime dispatch and services, with measured
        // translation/backend compilation time accounted for separately.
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
                try
                {
                    var published = backend.Publish(arena, image, spillBytes, services);
                    if (services is not null)
                    {
                        owner._builds++;
                        if (owner._profiling) owner._buildAddresses.Add(owner._compilingAddress);
                    }
                    return published;
                }
                finally { if (owner._profiling) owner._compilationTicks += Stopwatch.GetTimestamp() - started; }
            }
        }
    }
}
