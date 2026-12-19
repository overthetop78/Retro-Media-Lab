using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class FrameMemory : SafeHandle
    {
        private readonly object _gate = new();
        private Slot* _homes;
        private Slot* _arguments;
        private nuint _homeBytes;
        private nuint _argumentBytes;
        private bool _executing;
        private ulong _epoch;

        internal FrameMemory() : base(0, ownsHandle: true)
        {
            nuint bytes = Align(checked((nuint)sizeof(ExecutionFrame)));
            void* frame = NativeMemory.AlignedAlloc(bytes, AllocationConstants.SlotBytes);
            if (frame == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(frame, bytes);
            SetHandle((nint)frame);
        }

        public override bool IsInvalid => handle == 0;

        internal Lease Acquire(int homeBytes, int argumentCount)
            => Acquire(homeBytes, argumentCount, out _);

        internal Lease Acquire(int homeBytes, int argumentCount,
            out ExecutionFrame* pointer)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(homeBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);
            bool reference = false;
            DangerousAddRef(ref reference);
            try
            {
                lock (_gate)
                {
                    if (_executing)
                        throw new InvalidOperationException(IrErrors.FrameBusy);
                    ulong epoch = checked(_epoch + 1);
                    Grow(ref _homes, ref _homeBytes, checked((nuint)homeBytes));
                    Grow(ref _arguments, ref _argumentBytes,
                        checked((nuint)argumentCount * AllocationConstants.SlotBytes));
                    ExecutionFrame* frame = (ExecutionFrame*)DangerousGetHandle();
                    frame->Homes = _homes;
                    frame->HomeBytes = _homeBytes;
                    frame->Arguments = _arguments;
                    frame->ArgumentCapacity = _argumentBytes / AllocationConstants.SlotBytes;
                    _epoch = epoch;
                    _executing = true;
                    pointer = frame;
                    return new Lease(this, epoch);
                }
            }
            catch
            {
                if (reference)
                    DangerousRelease();
                throw;
            }
        }

        private void EnsureCapacity(ulong epoch, int homeBytes, int argumentCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(homeBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);
            lock (_gate)
            {
                if (!_executing || _epoch != epoch)
                    throw new ObjectDisposedException(nameof(Lease));
                ExecutionFrame* frame = (ExecutionFrame*)DangerousGetHandle();
                try
                {
                    Grow(ref _homes, ref _homeBytes, checked((nuint)homeBytes));
                    Grow(ref _arguments, ref _argumentBytes,
                        checked((nuint)argumentCount * AllocationConstants.SlotBytes));
                }
                finally
                {
                    frame->Homes = _homes;
                    frame->HomeBytes = _homeBytes;
                    frame->Arguments = _arguments;
                    frame->ArgumentCapacity = _argumentBytes / AllocationConstants.SlotBytes;
                }
            }
        }

        private ExecutionFrame* GetPointer(ulong epoch)
        {
            lock (_gate)
            {
                if (!_executing || _epoch != epoch)
                    throw new ObjectDisposedException(nameof(Lease));
                return (ExecutionFrame*)DangerousGetHandle();
            }
        }

        private void End(ulong epoch)
        {
            bool release = false;
            lock (_gate)
            {
                if (_executing && _epoch == epoch)
                {
                    _executing = false;
                    release = true;
                }
            }
            if (release)
                DangerousRelease();
        }

        private static nuint Align(nuint bytes)
            => checked(bytes + AllocationConstants.SlotBytes - 1) &
                ~(nuint)(AllocationConstants.SlotBytes - 1);

        private static void Grow(ref Slot* pointer, ref nuint capacity, nuint requested)
        {
            if (requested <= capacity)
                return;
            nuint bytes = Align(requested);
            Slot* replacement = (Slot*)NativeMemory.AlignedAlloc(bytes, AllocationConstants.SlotBytes);
            if (replacement == null)
                throw new OutOfMemoryException();
            Slot* previous = pointer;
            pointer = replacement;
            capacity = bytes;
            NativeMemory.AlignedFree(previous);
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.AlignedFree(_arguments);
            NativeMemory.AlignedFree(_homes);
            NativeMemory.AlignedFree((void*)handle);
            _arguments = null;
            _homes = null;
            handle = 0;
            return true;
        }

        internal ref struct Lease
        {
            private FrameMemory? _owner;
            private readonly ulong _epoch;
            internal Lease(FrameMemory owner, ulong epoch)
            {
                _owner = owner;
                _epoch = epoch;
            }
            internal ExecutionFrame* Pointer
                => (_owner ?? throw new ObjectDisposedException(nameof(Lease))).GetPointer(_epoch);
            internal void EnsureCapacity(int homeBytes, int argumentCount)
                => (_owner ?? throw new ObjectDisposedException(nameof(Lease)))
                    .EnsureCapacity(_epoch, homeBytes, argumentCount);

            public void Dispose()
            {
                FrameMemory? owner = _owner;
                _owner = null;
                owner?.End(_epoch);
            }
        }
    }
}
