using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class LinkConstants
    {
        internal const int Taken = 0;
        internal const int NotTaken = 1;
        internal const int Count = 2;
        internal const int Ways = 4;
        internal const int StorageCount = Count * Ways;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct LinkSlot
    {
        internal nint Entry;
        internal nint Links;
        internal ulong Pc;
        internal ulong Mode;
        internal ulong Variant;
    }

    internal static class LinkOffsets
    {
        internal static readonly int Stride = Marshal.SizeOf<LinkSlot>();
        internal static readonly int Entry = Offset(nameof(LinkSlot.Entry));
        internal static readonly int Links = Offset(nameof(LinkSlot.Links));
        internal static readonly int Pc = Offset(nameof(LinkSlot.Pc));
        internal static readonly int Mode = Offset(nameof(LinkSlot.Mode));
        internal static readonly int Variant = Offset(nameof(LinkSlot.Variant));
        private static int Offset(string field) => checked((int)Marshal.OffsetOf<LinkSlot>(field));
    }
}
