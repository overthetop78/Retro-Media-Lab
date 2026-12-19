using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal sealed class ExecutableMemory : SafeHandle, IExecutableMemory
    {
        private readonly object _gate = new();
        private readonly CodePool.Allocation _allocation;
        private byte[] _construction;
        private bool _publicationStarted;
        private bool _executable;
        public int Length { get; }
        public override bool IsInvalid => handle == 0;
        public nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return handle;
            }
        }
        public bool IsExecutable
        {
            get
            {
                lock (_gate)
                    return !IsClosed && _executable;
            }
        }

        private ExecutableMemory(int length) : base(0, ownsHandle: true)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Length = length;
            _construction = new byte[length];
            _allocation = CodePool.Allocate(length);
            SetHandle(_allocation.Address);
        }
        internal static ExecutableMemory Allocate(int length)
        {
            try
            {
                return new ExecutableMemory(length);
            }
            catch (Exception exception) when (TryClassifyUnavailable(exception, out _))
            {
                // Existing callers already handle this refusal family.
                // The original resource/library failure remains in InnerException.
                throw new PlatformNotSupportedException(MappingErrors.Unavailable, exception);
            }
        }

        public void Write(int offset, ReadOnlySpan<byte> bytes)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_publicationStarted)
                    throw new InvalidOperationException(MappingErrors.Published);
                if (offset < 0 || offset > Length || bytes.Length > Length - offset)
                    throw new ArgumentOutOfRangeException(nameof(offset));
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    bytes.CopyTo(_construction.AsSpan(offset));
                }
                finally
                {
                    if (borrowed)
                        DangerousRelease();
                }
            }
        }
        public void Publish()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_executable)
                    return;
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    _publicationStarted = true;
                    _allocation.Publish(_construction);
                    _executable = true;
                    _construction = [];
                }
                finally
                {
                    if (borrowed)
                        DangerousRelease();
                }
            }
        }
        protected override bool ReleaseHandle()
        {
            try
            {
                _allocation.Dispose();
                return true;
            }
            finally
            {
                _construction = [];
                handle = 0;
            }
        }
    }
}
