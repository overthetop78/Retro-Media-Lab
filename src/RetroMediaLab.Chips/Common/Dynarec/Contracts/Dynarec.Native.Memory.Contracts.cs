using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMemorySpace
    {
        internal nint Root;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePage
    {
        internal nint Backing;
        internal PageAccess Permissions;
        internal int ReadableBytes;
        internal nint ReadHost;
        internal ulong MappingVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeBacking
    {
        internal nint Host;
        internal int Length;
        internal BackingFlags Flags;
        internal ulong ContentVersion;
    }
}
