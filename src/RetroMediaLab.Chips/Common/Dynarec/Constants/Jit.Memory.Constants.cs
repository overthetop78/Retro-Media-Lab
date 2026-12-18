namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class MemoryConstants
    {
        internal const int AddressBits = sizeof(ulong) * 8;
        internal const int MinimumPageShift = 4;
        internal const int MaximumPageShift = 30;
        internal const int RadixBits = 9;
        internal const int RadixEntries = 1 << RadixBits;
        internal const ulong RadixMask = RadixEntries - 1;
        internal const int MaximumFlatIndexBits = 20;
        internal const byte X64PointerScale = 3;
        internal const int DescriptorShift = 5;
        internal const int DescriptorBytes = 1 << DescriptorShift;
        internal const int HostOffset = 0;
        internal const int FlagsOffset = 8;
        internal const int ValidBytesOffset = 12;
        internal const int PhysicalSpaceOffset = 16;
        internal const int PhysicalAddressOffset = 24;
    }
}
