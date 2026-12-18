namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal static class JitEncoding
    {
        internal const int ArithmeticLoad = 3;
        internal const int ArithmeticStore = 1;
        internal const int ArithmeticShift = 3;
        internal const int ShiftImmediate = 0xc1;
        internal const int ShiftCl = 0xd3;
        internal const int DoubleLeftImmediate = 0xa4;
        internal const int DoubleLeftCl = 0xa5;
        internal const int DoubleRightImmediate = 0xac;
        internal const int DoubleRightCl = 0xad;
        internal const int SetCondition = 0x90;
        internal const int ZeroExtendByte = 0xb6;
        internal const int ZeroExtendWord = 0xb7;
        internal const int MoveByteStore = 0x88;
        internal const int MoveStore = 0x89;
        internal const int OperandWord = 0x66;
        internal const int Unary = 0xf7;
        internal const int ComplementField = 2;
        internal const int NegateField = 3;
        internal const int MultiplyField = 4;
        internal const int MultiplySigned = 0xaf;
        internal const int Exchange = 0x87;
        internal const int MaximumByteRegister = 3;
        internal const int MaximumShift = 31;
    }
}
