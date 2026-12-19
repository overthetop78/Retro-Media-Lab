using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class CallbackBridge : SafeHandle
    {
#if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticCallbacks, _diagnosticCallbackTicks;
#endif
        private int _ownerThread;
        private readonly Native.Target _target;
        private readonly IFrontend _frontend;
        private readonly NativeMemoryKernel _memory;
        private readonly ExecutionClock _clock;
        private readonly Func<nint, CodeIdentity> _resolveIdentity;
        private readonly Action<BlockBinding> _retire;
        [ThreadStatic]
        private static CallbackBridge? s_cachedOwner;
        private GCHandle _weakOwner;
        private ExecutionFrame* _activeFrame;
        private bool _leased;
        private nint _identityLinks;
        private CodeIdentity? _identity;
        private ExceptionDispatchInfo? _failure;

        internal CallbackBridge(Native.Target target, IFrontend frontend,
            NativeMemoryKernel memory, ExecutionClock clock,
            Func<nint, CodeIdentity> resolveIdentity, Action<BlockBinding> retire)
            : base(0, ownsHandle: true)
        {
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(clock);
            ArgumentNullException.ThrowIfNull(resolveIdentity);
            ArgumentNullException.ThrowIfNull(retire);
            ValidateExecutionTarget(target);
            _ownerThread = Environment.CurrentManagedThreadId;
            _target = target;
            _frontend = frontend;
            _memory = memory;
            _clock = clock;
            _resolveIdentity = resolveIdentity;
            _retire = retire;
            try
            {
                SetHandle((nint)NativeMemory.AllocZeroed(
                    checked((nuint)(CallbackSlots.Count * IntPtr.Size))));
                if (handle == 0)
                    throw new OutOfMemoryException();
                _weakOwner = GCHandle.Alloc(this, GCHandleType.Weak);
                nint* table = (nint*)handle;
                table[CallbackSlots.Invoke] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Invoke;
                table[CallbackSlots.ReadMemory] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Read;
                table[CallbackSlots.WriteMemory] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Write;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;

        internal void Enter(ExecutionFrame* frame)
        {
            EnsureOwner();
            if (_leased || frame == null)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            bool acquired = false;
            try
            {
                DangerousAddRef(ref acquired);
                frame->OwnerHandle = GCHandle.ToIntPtr(_weakOwner);
                frame->HelperTable = handle;
                frame->HelperCount = checked((nuint)_frontend.Helpers.Count);
                _activeFrame = frame;
                _failure = null;
                _leased = true;
                s_cachedOwner = this;
            }
            catch
            {
                if (acquired)
                    DangerousRelease();
                throw;
            }
        }

        internal void Leave()
        {
            EnsureOwner();
            if (!_leased)
                return;
            if (ReferenceEquals(s_cachedOwner, this))
                s_cachedOwner = null;
            ExecutionFrame* frame = _activeFrame;
            _activeFrame = null;
            _identityLinks = 0;
            _identity = null;
            _leased = false;
            frame->OwnerHandle = 0;
            frame->HelperTable = 0;
            frame->HelperCount = 0;
            DangerousRelease();
        }

        internal void ResetIdentity()
        {
            EnsureOwner();
            _identityLinks = 0;
            _identity = null;
        }

        internal void ThrowFailure()
        {
            EnsureOwner();
            _failure?.Throw();
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Invoke(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.Invoke);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Read(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.ReadMemory);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Write(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.WriteMemory);

        private static uint Dispatch(ExecutionFrame* frame, Slot* arguments, int operation)
        {
            CallbackBridge? owner = null;
            try
            {
                if (frame == null || frame->OwnerHandle == 0)
                    return (uint)CallbackResult.Fault;
                owner = s_cachedOwner;
                if (owner is null || owner._activeFrame != frame ||
                    GCHandle.ToIntPtr(owner._weakOwner) != frame->OwnerHandle)
                {
                    owner = GCHandle.FromIntPtr(frame->OwnerHandle).Target as CallbackBridge;
                    if (owner is null)
                        return (uint)CallbackResult.Fault;
                    owner.EnsureOwner();
                }
                if (!owner._leased || owner._activeFrame != frame || owner._failure is not null)
                    return (uint)CallbackResult.Fault;
                s_cachedOwner = owner;
                return (uint)owner.Execute(frame, arguments, operation);
            }
            catch (Exception exception)
            {
                if (owner is not null)
                    owner._failure ??= ExceptionDispatchInfo.Capture(exception);
                return (uint)CallbackResult.Fault;
            }
            finally
            {
                GC.KeepAlive(owner);
            }
        }

        private CallbackResult Execute(ExecutionFrame* frame, Slot* arguments, int operation)
        {
#if RML_DYNAREC_DIAGNOSTICS
            long diagnosticStart = System.Diagnostics.Stopwatch.GetTimestamp();
            _diagnosticCallbacks++;
            try
            {
#endif
            if (arguments != frame->Arguments || frame->ArgumentCount < 0 ||
                (nuint)frame->ArgumentCount > frame->ArgumentCapacity)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            if (_identity is null || _identityLinks != frame->CurrentLinks)
            {
                _identity = _resolveIdentity(frame->CurrentLinks);
                _identityLinks = frame->CurrentLinks;
            }
            CodeIdentity identity = _identity;
            if (identity.Options.GuestFloatingEnvironment)
                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
            int helperId = frame->HelperId;
            HelperSignature? signature = null;
            if (operation == CallbackSlots.Invoke)
            {
                IReadOnlyList<HelperSignature> helpers = _frontend.Helpers;
                if ((uint)helperId >= (uint)helpers.Count)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
                signature = helpers[helperId];
                if (frame->ArgumentCount != signature.Arguments.Length)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
            }
            if (signature is null || signature.StateEffects != HelperStateEffects.None)
            {
                var instruction = new Key(frame->CheckpointPc, frame->Mode, frame->Variant);
                if (operation == CallbackSlots.Invoke)
                {
                    bool dirty = true;
                    if (identity.Options.TrackHelperStateWrites)
                    {
                        if (frame->AccessId is not (HelperStateSynchronization.Clean or HelperStateSynchronization.Dirty))
                            throw new InvalidOperationException(IrErrors.CallbackTiming);
                        dirty = frame->AccessId == HelperStateSynchronization.Dirty;
                    }
                    _frontend.PrepareHelper(helperId, instruction, dirty);
                }
                else
                    _frontend.SetInstructionPoint(instruction);
            }
            _clock.BeforeCallback(frame, identity.BaseCycles);
            CallbackEffect effect;
            if (operation == CallbackSlots.Invoke)
            {
                effect = _frontend.InvokeHelper(helperId,
                    new ReadOnlySpan<Slot>(arguments, frame->ArgumentCount), out Slot result);
                frame->Result = result;
            }
            else
            {
                bool write = operation == CallbackSlots.WriteMemory;
                int expected = write ? 2 : 1;
                if (frame->ArgumentCount != expected)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
                Access access = identity.GetAccess(frame->AccessId);
                ulong address = arguments[0].Low;
                Span<byte> storage = stackalloc byte[AllocationConstants.SlotBytes];
                Span<byte> bytes = storage.Slice(0, access.Bytes);
                if (write)
                {
                    if (_memory.TryWrite(access, address, arguments[1], _retire))
                        effect = new CallbackEffect(CallbackResult.Completed);
                    else
                    {
                        MemoryValueCodec.Encode(arguments[1], access, bytes);
                        effect = _frontend.WriteMemorySlow(access, address, bytes);
                    }
                }
                else if (_memory.TryRead(access, address, out Slot value))
                {
                    frame->Result = value;
                    effect = new CallbackEffect(CallbackResult.Completed);
                }
                else
                {
                    effect = _frontend.ReadMemorySlow(access, address, bytes);
                    if (effect.Result == CallbackResult.Completed)
                        frame->Result = MemoryValueCodec.Decode(bytes, access);
                }
            }
            _clock.AfterCallback(frame, effect);
            if (identity.Options.GuestFloatingEnvironment)
            {
                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                ValidateFloatingEnvironment(_target, environment);
                WriteFloatingEnvironment(frame, environment);
            }
            return effect.Result;
#if RML_DYNAREC_DIAGNOSTICS
            }
            finally { _diagnosticCallbackTicks += System.Diagnostics.Stopwatch.GetTimestamp() - diagnosticStart; }
#endif
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.Free((void*)handle);
            handle = 0;
            if (_weakOwner.IsAllocated)
                _weakOwner.Free();
            return true;
        }

        internal void ValidateOwnershipTransfer()
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_leased || _activeFrame != null)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }
        internal void TransferOwner(int thread) => _ownerThread = thread;

    }
}
