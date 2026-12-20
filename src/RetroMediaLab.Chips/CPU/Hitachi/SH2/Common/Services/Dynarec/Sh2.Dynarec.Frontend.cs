using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Buffers;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed unsafe partial class PortableFrontend :
        Dynarec.IRegionFrontend, ISh2NativeServices, IDisposable
    {
        private readonly Sh2<TBus> _cpu;
        private readonly PortableStateLayout _layout;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private BorrowedState? _stateHandle;
        private MemoryHandle _registerPin;
        private BorrowedMemory? _registerStorage;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private readonly Dictionary<ulong, HashSet<Dynarec.TranslationLocation>> _cachedLocations = [];
        private readonly Queue<Dynarec.TranslationLocation> _cacheOrder = [];
        private int _cachedCount;
        private bool _running;
        private bool _executingNative;
        private bool _invalidated;
        private bool _disposed;

        internal PortableFrontend(Sh2<TBus> cpu)
        {
            _cpu = cpu;
            _layout = PortableStateLayout.For(cpu);
            try
            {
                _stateHandle = new(cpu._portableStatePointer);
                _registerPin = cpu.R.AsMemory().Pin();
                _registerStorage = new((nint)_registerPin.Pointer, Sh2CompilationConstants.RegisterBytes);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution, Layouts);
                _memory.MapRam(Sh2CompilationConstants.RegisterSpace, 0, _registerStorage.Memory);
                _services = Sh2NativeServices.Create();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Sh2CompilationConstants.DispatchAddressBits, Sh2CompilationConstants.InstructionAlignmentShift),
                    Sh2CompilationConstants.ArenaBytes, false, false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        public Dynarec.TranslationIdentity Identity => new(new Guid(Sh2CompilationConstants.FrontendId),
            Sh2CompilationConstants.FrontendRevision, _layout.Revision, Sh2CompilationConstants.HelperRevision);
        public int StateBytes => _layout.StateBytes;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        }
        internal void BeginBatch()
        {
            EnsureOwner();
            if (_running || _cpu._portableStatePointer == 0)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _stateHandle!.SetAddress(_cpu._portableStatePointer);
            PrepareReadViews();
            ApplyReadPageRefreshes();
            if (_invalidated) ApplyInvalidation();
            _running = true;
        }
        internal void EndBatch()
        {
            _running = false;
            _stateHandle!.SetAddress(0);
        }
        internal void Invalidate()
        {
            EnsureOwner();
            _invalidated = true;
            if (!_executingNative) ApplyInvalidation();
        }
        private void ApplyInvalidation()
        {
            _runtime!.Invalidate(Sh2CompilationConstants.CodeSpace, 0,
                1UL << Sh2CompilationConstants.DispatchAddressBits);
            _cachedLocations.Clear();
            _cacheOrder.Clear();
            _cachedCount = 0;
            _invalidated = false;
        }
        internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);

        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
        {
            if (location != _cpu.GetPortableKey())
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            Dynarec.IrRegion region = new PortableInstructionEmitter(_layout, location).Compile();
            TrackTranslation(location);
            return region;
        }
        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Sh2CompilationConstants.CodeSpace &&
                dependency.Address == _cpu._portableFetchAddress &&
                dependency.Length == sizeof(ushort) && dependency.Generation == _cpu._portableOpcode;

        private void TrackTranslation(Dynarec.TranslationLocation location)
        {
            if (_cachedLocations.TryGetValue(location.Pc, out var current) && current.Contains(location))
                return;
            while (_cachedCount >= _cpu._compiledBlockCacheCapacity)
            {
                if (!_cacheOrder.TryDequeue(out var oldest))
                    throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                if (!_cachedLocations.TryGetValue(oldest.Pc, out var previous) || !previous.Contains(oldest))
                    continue;
                _runtime!.Invalidate(Sh2CompilationConstants.CodeSpace, oldest.Pc, sizeof(ushort));
                _cachedCount -= previous.Count;
                _cachedLocations.Remove(oldest.Pc);
            }
            if (!_cachedLocations.TryGetValue(location.Pc, out current))
                _cachedLocations.Add(location.Pc, current = []);
            current.Add(location);
            _cacheOrder.Enqueue(location);
            _cachedCount++;
        }
        internal void ExecuteBody(ushort opcode, uint address)
        {
            if (!_running) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _cpu._portableOpcode = opcode;
            _cpu._portableFetchAddress = address;
            _cpu._portablePoint = (uint)Sh2CompilationConstants.Point.Execute;
            _cpu.GetPortableKey();
            try
            {
                Dynarec.NativeExecutionResult result;
                _executingNative = true;
                try
                {
                    result = _runtime!.Run(_stateHandle!, StateBytes, _serviceOwner,
                        _cpu.GetPortableKey(), Sh2CompilationConstants.BodyBudget,
                        Sh2CompilationConstants.BodyBudget, Dynarec.FloatingEnvironment.Default);
                }
                finally
                {
                    _executingNative = false;
                    GC.KeepAlive(this);
                }
                if (_invalidated) ApplyInvalidation();
                ApplyReadPageRefreshes();
                if (!_cpu._portableDisposePending &&
                    (result.Reason != Dynarec.ExitReason.Stop ||
                     result.Executed != Sh2CompilationConstants.BodyBudget || result.Remaining != 0 ||
                     result.Location != _cpu.GetPortableKey() ||
                     (Sh2CompilationConstants.Point)_cpu._portablePoint != Sh2CompilationConstants.Point.Complete))
                    throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            }
            finally
            {
                _cpu._portablePoint = (uint)Sh2CompilationConstants.Point.None;
                GC.KeepAlive(this);
            }
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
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
                try { ReleaseReadViews(unmap: false); }
                catch (Exception error) { Record(error); }
                finally
                {
                    try { _registerPin.Dispose(); }
                    catch (Exception error) { Record(error); }
                    Release(_registerStorage); _registerStorage = null;
                    Release(_serviceOwner); _serviceOwner = null;
                    Release(_stateHandle); _stateHandle = null;
                    _cachedLocations.Clear();
                    _cacheOrder.Clear();
                    _cachedCount = 0;
                    _disposed = true;
                }
            }
            if (failure is not null) throw failure;
            void Record(Exception error)
                => failure = failure is null ? error : new AggregateException(failure, error);
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { Record(error); }
            }
        }
        private sealed class BorrowedState : SafeHandle
        {
            internal BorrowedState(nint address) : base(0, true)
            {
                if (address == 0) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                SetHandle(address);
            }
            internal void SetAddress(nint address) => SetHandle(address);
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
