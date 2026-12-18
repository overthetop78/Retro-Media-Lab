namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal static class FmaEncoding
    {
        internal const int VexPrefix = 0xC4, IntelMap = 0xE2, IntelOpcode = 0xB9;
        internal const int IntelSingle = 0x01, IntelDouble = 0x81, RegisterForm = 0xC0;
        internal const uint ArmSingle = 0x1F000000, ArmDouble = 0x1F400000;
        internal const int ArmLeftShift = 5, ArmAccumulatorShift = 10, ArmRightShift = 16;
    }
}
