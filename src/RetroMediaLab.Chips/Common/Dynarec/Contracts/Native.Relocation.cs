namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum RelocationKind : byte
    {
        Absolute32, Absolute64, Relative32, Relative32X86, Arm64Branch26, Arm64PageAddress, Arm64Move64
    }
    internal readonly record struct Relocation(
        int Offset, RelocationKind Kind, int TargetOffset, nuint ExternalTarget,
        bool IsExternal = false, long Addend = 0);

    internal static class RelocationConstants
    {
        internal const int BranchBits = 26;
        internal const uint BranchMask = (1u << BranchBits) - 1;
        internal const int ArmPageShift = 12;
        internal const ulong ArmPageMask = (1UL << ArmPageShift) - 1;
        internal const int ArmPageImmediateBits = 21;
        internal const uint ArmPageImmediateMask = 0x60ffffe0;
        internal const uint ArmAddImmediateMask = 0x007ffc00;
        internal const uint ArmMoveImmediateMask = 0x001fffe0;
        internal const int ArmWordBytes = sizeof(uint);
        internal const int ArmMoveChunks = sizeof(ulong) / sizeof(ushort);
        internal const int ArmMoveChunkBits = sizeof(ushort) * 8;
    }
}
