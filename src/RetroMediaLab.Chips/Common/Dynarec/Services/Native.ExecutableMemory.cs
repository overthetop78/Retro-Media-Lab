using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal abstract class ExecutableMemory : SafeHandle, IExecutableMemory
    {
        private readonly object _gate = new();
        private bool _executable;
        private bool _publicationStarted;
        public int Length { get; }
        public override bool IsInvalid => handle == 0 || handle == -1;
        public nint Address { get { ObjectDisposedException.ThrowIf(IsClosed, this); return handle; } }
        public bool IsExecutable { get { lock (_gate) return !IsClosed && _executable; } }

        protected ExecutableMemory(int length) : base(0, true)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Length = length;
        }

        internal static ExecutableMemory Allocate(int length)
        {
            if (OperatingSystem.IsWindows()) return new Windows.ExecutableMemory(length);
            if (OperatingSystem.IsLinux()) return new Linux.ExecutableMemory(length);
            throw new PlatformNotSupportedException("Executable memory requires Windows or Linux.");
        }

        public unsafe void Write(int offset, ReadOnlySpan<byte> bytes)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_publicationStarted) throw new InvalidOperationException("Published executable memory is immutable.");
                if (offset < 0 || offset > Length || bytes.Length > Length - offset)
                    throw new ArgumentOutOfRangeException(nameof(offset));
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    bytes.CopyTo(new Span<byte>((void*)(handle + offset), bytes.Length));
                }
                finally { if (borrowed) DangerousRelease(); }
            }
        }

        public void Publish()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_executable) return;
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    _publicationStarted = true;
                    ProtectAndSynchronize();
                    _executable = true;
                }
                finally { if (borrowed) DangerousRelease(); }
            }
        }

        protected abstract void ProtectAndSynchronize();
    }
}
