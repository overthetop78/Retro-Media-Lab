using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Linux
{
    // Owns a relocated .eh_frame image. CIE/FDE contents are supplied by the
    // compiler, including absolute code addresses; this class does not invent CFI.
    internal sealed unsafe class Unwind : SafeHandle
    {
        private Native.ExecutableMemory? _code;
        private bool _codeLease;
        private bool _registered;
        public override bool IsInvalid => handle == 0;
        private Unwind() : base(0, true) { }

        internal static Unwind Register(Native.ExecutableMemory code, ReadOnlySpan<byte> relocatedEhFrame)
        {
            if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("DWARF frame registration requires Linux.");
            ArgumentNullException.ThrowIfNull(code);
            if (!code.IsExecutable) throw new InvalidOperationException("Publish code before registering unwind information.");
            ValidateRecords(relocatedEhFrame);
            var registration = new Unwind();
            bool complete = false;
            try
            {
                registration._code = code;
                registration.SetHandle((nint)NativeMemory.Alloc((nuint)relocatedEhFrame.Length));
                if (registration.IsInvalid) throw new OutOfMemoryException();
                code.DangerousAddRef(ref registration._codeLease);
                relocatedEhFrame.CopyTo(new Span<byte>((void*)registration.handle, relocatedEhFrame.Length));
                RegisterFrame(registration.handle);
                registration._registered = true;
                complete = true;
                return registration;
            }
            finally { if (!complete) registration.Dispose(); }
        }

        private static void ValidateRecords(ReadOnlySpan<byte> frame)
        {
            int offset = 0;
            while (frame.Length - offset >= 4)
            {
                uint size = BinaryPrimitives.ReadUInt32LittleEndian(frame.Slice(offset, 4));
                if (size == 0 && offset == frame.Length - 4 && offset > 0) return;
                if (size < 4 || size > (uint)(frame.Length - offset - 4)) break;
                offset = checked(offset + 4 + (int)size);
            }
            throw new ArgumentException("Expected complete 32-bit-length DWARF records and a zero terminator.", nameof(frame));
        }

        protected override bool ReleaseHandle()
        {
            if (_registered) DeregisterFrame(handle);
            _registered = false;
            NativeMemory.Free((void*)handle);
            if (_codeLease) _code!.DangerousRelease();
            _codeLease = false;
            _code = null;
            return true;
        }

        [DllImport("libgcc_s.so.1", EntryPoint = "__register_frame")] private static extern void RegisterFrame(nint frame);
        [DllImport("libgcc_s.so.1", EntryPoint = "__deregister_frame")] private static extern nint DeregisterFrame(nint frame);
    }
}
