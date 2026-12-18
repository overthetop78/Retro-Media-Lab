namespace RetroMediaLab.Chips.Common.Dynarec;

internal static class NativeLeadingZerosEncoding
{
    internal const int Escape = 0x0F;
    internal const int BitScanReverse = 0xBD;
    internal const int RegisterForm = 0xC0;
    internal const int RegisterShift = 3;
    internal const int RegisterMask = 7;
    internal const int HighestWordBit = 31;
    internal const uint ZeroResult = 32;
    internal const uint ArmCountLeadingZerosWord = 0x5AC01000;
    internal const int ArmSourceShift = 5;
}
