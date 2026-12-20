using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class ExecutionStorage : SafeHandle
    {
        private const nuint Alignment = Limits.StorageAlignment;
        private readonly int _ownerThread;
        private nint _spills;
        private nuint _spillBytes;
        private FaultSink? _fault;
        private ulong _epoch;
        private bool _active;

        internal ExecutionStorage() : base(0, ownsHandle: true)
        {
            _ownerThread = Environment.CurrentManagedThreadId;
            nuint bytes = Align(checked((nuint)sizeof(NativeContext)));
            void* context = NativeMemory.AlignedAlloc(bytes, Alignment);
            if (context == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(context, bytes);
            SetHandle((nint)context);
            try
            {
                _fault = new FaultSink();
                ((NativeContext*)context)->FaultOwner = _fault.Address;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;

        internal bool IsExecuting
        {
            get { EnsureOwner(); return _active; }
        }

        internal void EnsureSpillCapacity(nuint spillBytes)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_active)
                throw Errors.Create(ErrorCode.Session);
            Grow(ref _spills, ref _spillBytes, spillBytes);
            NativeContext* context = (NativeContext*)handle;
            context->Spills = _spills;
            context->SpillBytes = _spillBytes;
        }

        internal Session Enter(nint state, nint memory, nint dispatch,
            nint serviceOwner, TranslationLocation location, ulong budget)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_active || state == 0 || dispatch == 0 || budget > long.MaxValue)
                throw Errors.Create(ErrorCode.Session);
            bool reference = false;
            try
            {
                DangerousAddRef(ref reference);
                ulong epoch = checked(_epoch + 1);
                Exception? previous = _fault?.Take();
                if (previous is not null) throw Errors.Wrap(previous);
                NativeContext* context = (NativeContext*)handle;
                context->State = state;
                context->Memory = memory;
                context->Dispatch = dispatch;
                context->ServiceOwner = serviceOwner;
                context->Location = location;
                context->Budget = budget;
                context->RunLimit = budget;
                context->Executed = 0;
                context->Committed = 0;
                context->Reason = ExitReason.None;
                context->ExitMap = 0;
                context->ReturnAddress = 0;
                context->DispatchAddress = 0;
                // PendingFlags is not cleared: another thread may have posted Stop.
                _epoch = epoch;
                _active = true;
                return new Session(this, context, epoch);
            }
            catch
            {
                if (reference) DangerousRelease();
                throw;
            }
        }

        internal void Signal(Pending pending)
        {
            if ((pending & ~(Pending.Stop | Pending.Interrupt | Pending.Invalidated | Pending.Deadline)) != 0)
                throw new ArgumentOutOfRangeException(nameof(pending));
            bool reference = false;
            try
            {
                DangerousAddRef(ref reference);
                NativeContext* context = (NativeContext*)DangerousGetHandle();
                Interlocked.Or(ref context->PendingFlags, (int)pending);
            }
            finally
            {
                if (reference) DangerousRelease();
            }
        }

        internal Pending TakePending()
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(IsClosed, this);
            NativeContext* context = (NativeContext*)handle;
            ref int pending = ref context->PendingFlags;
            return Volatile.Read(ref pending) == 0 ? Pending.None
                : (Pending)Interlocked.Exchange(ref pending, 0);
        }

        private void Leave(ulong epoch)
        {
            EnsureOwner();
            if (!_active || epoch != _epoch)
                return;
            _active = false;
            NativeContext* context = (NativeContext*)handle;
            context->State = 0;
            context->Memory = 0;
            context->Dispatch = 0;
            context->ServiceOwner = 0;
            DangerousRelease();
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw Errors.Create(ErrorCode.Session);
        }

        private static nuint Align(nuint bytes)
            => checked(bytes + Alignment - 1) & ~(Alignment - 1);

        private static void Grow(ref nint address, ref nuint capacity, nuint requested)
        {
            if (requested <= capacity)
                return;
            nuint bytes = Align(requested);
            void* replacement = NativeMemory.AlignedAlloc(bytes, Alignment);
            if (replacement == null)
                throw new OutOfMemoryException();
            // No session is active, so old temporary values are not live.
            nint old = address;
            address = (nint)replacement;
            capacity = bytes;
            NativeMemory.AlignedFree((void*)old);
        }

        internal Exception? TakeFault()
        {
            EnsureOwner();
            return _fault?.Take();
        }

        protected override bool ReleaseHandle()
        {
            bool success = true;
            try { _fault?.Dispose(); }
            catch { success = false; }
            finally
            {
                _fault = null;
                NativeMemory.AlignedFree((void*)_spills);
                NativeMemory.AlignedFree((void*)handle);
                _spills = 0;
                handle = 0;
            }
            return success;
        }

        internal ref struct Session
        {
            private ExecutionStorage? _owner;
            private readonly ulong _epoch;
            private readonly NativeContext* _pointer;

            internal Session(ExecutionStorage owner, NativeContext* pointer, ulong epoch)
            {
                _owner = owner;
                _pointer = pointer;
                _epoch = epoch;
            }

            internal NativeContext* Pointer
            {
                get
                {
                    ExecutionStorage owner = _owner ??
                        throw new ObjectDisposedException(nameof(Session));
                    if (!owner._active || owner._epoch != _epoch)
                        throw new ObjectDisposedException(nameof(Session));
                    return _pointer;
                }
            }

            public void Dispose()
            {
                ExecutionStorage? owner = _owner;
                _owner = null;
                owner?.Leave(_epoch);
            }
        }
    }
}
