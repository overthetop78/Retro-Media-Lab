namespace RetroMediaLab.Chips.Common.Dynarec;

internal static class NativeConversionEncoding
{
    internal const int SinglePrefix = 0xF3;
    internal const int DoublePrefix = 0xF2;
    internal const int Escape = 0x0F;
    internal const int IntegerToFloat = 0x2A;
    internal const int RegisterForm = 0xC0;
    internal const int ModRmRegisterShift = 3;
    internal const int RegisterMask = 7;
    internal const uint ArmSignedWordToSingle = 0x1E220000;
    internal const uint ArmSignedWordToDouble = 0x1E620000;
    internal const int ArmSourceShift = 5;
    internal const int FloatToIntegerTruncate = 0x2C;
    internal const uint ArmSingleToSignedWordTruncate = 0x1E380000;
    internal const uint ArmDoubleToSignedWordTruncate = 0x1E780000;
}
