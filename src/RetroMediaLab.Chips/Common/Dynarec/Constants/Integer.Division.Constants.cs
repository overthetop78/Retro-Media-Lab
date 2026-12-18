namespace RetroMediaLab.Chips.Common.Dynarec;

internal static class IntegerDivisionConstants
{
    internal const int X86DwordGroup = 0xf7;
    internal const int X86UnsignedGroup = 6;
    internal const int X86SignedGroup = 7;
    internal const int X86SignExtendDividend = 0x99;
    internal const uint Arm64Unsigned = 0x1ac00800;
    internal const uint Arm64Signed = 0x1ac00c00;
    internal const uint SignedMinimum32 = 1u << (sizeof(uint) * 8 - 1);
    internal const int MinusOne32 = -1;
}
