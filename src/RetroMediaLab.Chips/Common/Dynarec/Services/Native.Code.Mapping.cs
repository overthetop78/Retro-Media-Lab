using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    // One mapping owns an arena, not one allocation per translated block.
    internal abstract class CodeMapping : SafeHandle
    {
        private readonly PendingReleases.Record _release;
        internal int Length { get; }
        public override bool IsInvalid => handle == 0 || handle == -1;
        internal nint ExecutableAddress
        {
            get { ObjectDisposedException.ThrowIf(IsClosed, this); return handle; }
        }
        protected CodeMapping(int length) : base(0, true)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Length = length;
            _release = new PendingReleases.Record(TryReleaseResources);
        }

        internal void Write(int offset, ReadOnlySpan<byte> code)
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (offset < 0 || offset > Length || code.Length > Length - offset)
                throw new ArgumentOutOfRangeException(nameof(offset));
            if (code.IsEmpty) return;
            bool borrowed = false;
            try
            {
                DangerousAddRef(ref borrowed);
                Copy(offset, code);
                Synchronize(offset, code.Length);
                Thread.MemoryBarrier();
            }
            finally { if (borrowed) DangerousRelease(); }
        }

        protected abstract void Copy(int offset, ReadOnlySpan<byte> code);
        protected abstract void Synchronize(int offset, int length);
        protected abstract bool TryReleaseResources();
        protected sealed override bool ReleaseHandle() => PendingReleases.ReleaseOrQueue(_release);
        protected void AbortConstruction() => PendingReleases.ReleaseOrQueue(_release);

        internal static CodeMapping Create(int length)
        {
            if (OperatingSystem.IsWindows()) return new Windows.CodeMapping(length);
            if (OperatingSystem.IsLinux()) return new Linux.CodeMapping(length);
            if (OperatingSystem.IsMacOS()) return new MacOS.CodeMapping(length);
            throw new PlatformNotSupportedException(AbiErrors.Platform);
        }
    }
}
