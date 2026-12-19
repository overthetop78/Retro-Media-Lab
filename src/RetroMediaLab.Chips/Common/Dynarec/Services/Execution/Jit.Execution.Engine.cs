using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine : IDisposable
    {
        private readonly object _instance = new();
        private int _ownerThread;
        private readonly Native.Target _target;
        private readonly CodeOptions _options;
        private readonly RuntimePolicy _policy;
        private readonly IFrontend _frontend;
        private readonly Native.SharedCodeCache<Native.Target> _entries;
        private readonly Native.SharedCodeCache<CodeIdentity> _code;
        private readonly Dictionary<Key, uint> _heat = [];
        private readonly Queue<Key> _heatOrder = new();
        private readonly FrameMemory _frames = null!;
        private readonly NativeMemoryKernel _memory = null!;
        private readonly DependencyIndex _dependencies = null!;
        private readonly BindingRegistry _bindings = null!;
        private readonly ExecutionClock _clock = null!;
        private readonly CallbackBridge _callbacks = null!;
        private readonly MemoryContext _memoryContext = null!;
        private readonly CompilationQueue _compilations = null!;
        private readonly Action<CompilationWork> _publishCompilation = null!;
        private Native.SharedCodeCache<Native.Target>.Lease? _entry;
        private IDisposable? _compilerOwner;
        private ExecutionFrame* _runningFrame;
        private ulong _generation = 1;
        private bool _attached;
        private bool _running;
        private bool _disposed;
        internal Native.Availability? LastNativeUnavailability { get; private set; }

        internal ExecutionEngine(IFrontend frontend, Native.Target target,
            CodeOptions options, RuntimePolicy policy, ReadOnlySpan<MemoryLayout> memoryLayouts,
            Native.SharedCodeCache<Native.Target> entries,
            Native.SharedCodeCache<CodeIdentity> code, SemaphoreSlim compilerSlots,
            Native.SharedCodeCache<Native.Target>? compactEntries = null)
        {
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(entries);
            ArgumentNullException.ThrowIfNull(code);
            ArgumentNullException.ThrowIfNull(compilerSlots);
            policy.Validate();
            ValidateExecutionTarget(target);
            if (frontend.StatePointer == 0 || frontend.StateBytes <= 0)
                throw new ArgumentException(IrErrors.State);
            _ownerThread = Environment.CurrentManagedThreadId;
            _frontend = frontend;
            _target = target;
            bool guestFloatingEnvironment = frontend.UsesGuestFloatingEnvironment;
            bool compactEntry = compactEntries is not null &&
                !guestFloatingEnvironment &&
                target.Architecture == Native.Architecture.X64 &&
                target.Convention == Native.CallingConvention.WindowsX64;
            _options = options with
            {
                GuestFloatingEnvironment = guestFloatingEnvironment,
                CompactEntry = compactEntry
            };
            _policy = policy;
            _entries = compactEntry ? compactEntries! : entries;
            _code = code;
            try
            {
                _frames = new FrameMemory();
                _memory = new NativeMemoryKernel(_instance, memoryLayouts,
                    _ownerThread, policy.CodePageShift);
                _dependencies = new DependencyIndex(_instance, _ownerThread,
                    policy.CodePageShift, _memory.ObservationChanged);
                _memory.AttachIndex(_dependencies);
                _bindings = new BindingRegistry(_instance, policy.MaximumBindings,
                    _dependencies, SignalCodeChanged,
                    releaseIdleForCapacity: _code.TrimIdleForCapacity);
                _clock = new ExecutionClock(frontend);
                _callbacks = new CallbackBridge(target, frontend, _memory, _clock,
                    _bindings.ResolveIdentity, _bindings.Retire);
                _memoryContext = new MemoryContext(_memory, _bindings.Retire);
                _compilations = new CompilationQueue(_ownerThread,
                    policy.MaximumPendingCompilations, code, compilerSlots);
                _publishCompilation = PublishCompilation;
                _attached = true;
                frontend.AttachMemory(_memoryContext);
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
                throw new InvalidOperationException(IrErrors.Link);
        }

        internal void AdoptCompilationOwner(IDisposable owner)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(owner);
            if (_running || _compilerOwner is not null)
                throw new InvalidOperationException(IrErrors.Compilation);
            _compilerOwner = owner;
        }

        private void SignalCodeChanged()
        {
            if (_runningFrame != null)
                AddPending(_runningFrame, PendingExit.CodeChanged);
        }

        // The only cross-thread mutation is an atomic request, not a memory mapping.
        internal void RequestInterrupt() => Signal(PendingExit.Interrupt);
        internal void RequestStop() => Signal(PendingExit.Stop);

        private void Signal(PendingExit request)
        {
            bool reference = false;
            try
            {
                _frames.DangerousAddRef(ref reference);
                AddPending((ExecutionFrame*)_frames.DangerousGetHandle(), request);
            }
            finally
            {
                if (reference)
                    _frames.DangerousRelease();
            }
        }
    }
}

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        public void Dispose()
        {
            if (_disposed)
                return;
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            ExceptionDispatchInfo? error = null;
            void Release(Action cleanup)
            {
                try
                {
                    cleanup();
                }
                catch (Exception exception)
                {
                    error ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
            try
            {
                if (_compilations is not null)
                    Release(_compilations.Dispose);
                if (_attached)
                {
                    try
                    {
                        Release(() => _frontend.DetachMemory(_memoryContext));
                    }
                    finally
                    {
                        _attached = false;
                    }
                }
            }
            finally
            {
                try
                {
                    if (_memoryContext is not null)
                        Release(_memoryContext.Detach);
                    if (_bindings is not null)
                        Release(_bindings.Dispose);
                }
                finally
                {
                    try
                    {
                        if (_callbacks is not null)
                            Release(_callbacks.Dispose);
                        if (_entry is not null)
                            Release(_entry.Dispose);
                        _entry = null;
                    }
                    finally
                    {
                        if (_memory is not null)
                            Release(_memory.Dispose);
                        if (_frames is not null)
                            Release(_frames.Dispose);
                        _heat.Clear();
                        _heatOrder.Clear();
                        _disposed = true;
                        if (_compilerOwner is not null)
                            Release(_compilerOwner.Dispose);
                        _compilerOwner = null;
                    }
                }
            }
            GC.KeepAlive(this);
            error?.Throw();
        }
    }
}

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        internal bool HasBinding(Key key)
        {
            EnsureOwner();
            return _bindings.TryGet(key, out _);
        }

        // Precondition: the frontend owner holds its exclusive CPU/lifetime lease.
        // This is a cold hand-off, not a way to enter an engine concurrently.
        internal void TransferOwnership()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _runningFrame != null)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            int thread = Environment.CurrentManagedThreadId;
            if (_ownerThread == thread) return;

            // Validate every participant before changing any owner identity.
            _compilations.ValidateOwnershipTransfer();
            _dependencies.ValidateOwnershipTransfer();
            _memory.ValidateOwnershipTransfer();
            _memoryContext.ValidateOwnershipTransfer();
            _callbacks.ValidateOwnershipTransfer();
            _bindings.ValidateOwnershipTransfer();

            _compilations.TransferOwner(thread);
            _dependencies.TransferOwner(thread);
            _memory.TransferOwner(thread);
            _memoryContext.TransferOwner(thread);
            _callbacks.TransferOwner(thread);
            _bindings.TransferOwner(thread);
            _ownerThread = thread;
        }
    }
}
