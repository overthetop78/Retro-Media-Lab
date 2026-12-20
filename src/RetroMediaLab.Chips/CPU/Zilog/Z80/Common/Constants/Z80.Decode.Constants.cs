namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants;

internal static class Z80DecodeConstants
{
    internal const int OpcodeCount = byte.MaxValue + 1;
    internal const int GroupShift = 6, RegisterShift = 3, PairShift = 4;
    internal const int GroupMask = 0xC0, RegisterMask = 7, PairMask = 3;
    internal const int PairPatternMask = 0xCF, RegisterPatternMask = 0xC7, IncrementPatternMask = 0xC6;
    internal const int LoadGroup = 0x40, ArithmeticGroup = 0x80;
    internal const int RestartMask = 0x38;
}
