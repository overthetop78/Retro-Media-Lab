namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal static class JitEncoding
    {
        internal const uint Wide = 1u << 31;
        internal const uint ShiftLeftVariable = 0x1ac02000;
        internal const uint ShiftRightVariable = 0x1ac02400;
        internal const uint ShiftArithmeticVariable = 0x1ac02800;
        internal const uint RotateVariable = 0x1ac02c00;
        internal const uint Select = 0x1a800000;
        internal const uint SetCondition = 0x1a9f07e0;
        internal const uint Complement = 0x2a2003e0;
        internal const uint ReverseWord = 0x5ac00800;
        internal const uint ReverseDoubleWord = 0xdac00c00;
        internal const uint ReverseHalfWords = 0x5ac00400;
        internal const int ConditionShift = 12;
        internal const int RightRegisterShift = 16;
        internal const int LeftRegisterShift = 5;
        internal const int ScalarMemoryImmediate = 4095;
        internal const int SignedMemoryMinimum = -256;
        internal const int SignedMemoryMaximum = 255;
    }
}
