using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class MemoryOffsets
    {
        internal static readonly int SpaceBytes = Marshal.SizeOf<NativeMemorySpace>();
        internal static readonly int Root = checked((int)Marshal.OffsetOf<NativeMemorySpace>(nameof(NativeMemorySpace.Root)));
        internal static readonly int Backing = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.Backing)));
        internal static readonly int Permissions = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.Permissions)));
        internal static readonly int ReadableBytes = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.ReadableBytes)));
        internal static readonly int ReadHost = checked((int)Marshal.OffsetOf<NativePage>(nameof(NativePage.ReadHost)));
        internal static readonly int Host = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Host)));
        internal static readonly int Length = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Length)));
        internal static readonly int Flags = checked((int)Marshal.OffsetOf<NativeBacking>(nameof(NativeBacking.Flags)));
    }
}
