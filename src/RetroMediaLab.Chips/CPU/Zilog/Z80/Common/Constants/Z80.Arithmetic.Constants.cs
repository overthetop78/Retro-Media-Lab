namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants;

internal static class Z80ArithmeticConstants
{
    internal const uint WordMask = ushort.MaxValue;
    internal const uint ByteMask = byte.MaxValue;
    internal const int ByteValueCount = byte.MaxValue + 1;
    internal const int CarryTableOffset = ByteValueCount * ByteValueCount;
    internal const int FlagsTableCount = 7;
    internal const int NibbleMask = 15, DecimalDigitMaximum = 9, DecimalMaximum = 0x99;
    internal const int DecimalLowCorrection = 6, DecimalHighCorrection = 0x60;
    internal const int WordOverflowFlagShift = WordOverflowShift;
    internal const int SmallFlagsBits = ByteBits, LargeFlagsBits = 2 * ByteBits + 1;
    internal const string FlagsError = "Z80 native flags table access is invalid.";
    internal const uint WordSign = 0x8000;
    internal const int ByteBits = 8, WordBits = 16, WordOverflowShift = 13;
    internal const uint Carry = 0x01, Subtract = 0x02, ParityOverflow = 0x04;
    internal const uint HalfCarry = 0x10, Zero = 0x40, Sign = 0x80, ResultBits = 0x28;
}
