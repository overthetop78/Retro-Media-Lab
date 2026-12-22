namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class IntelRegisters
    {
        internal const int Accumulator = 0;
        internal const int Count = 1;
        internal const int Data = 2;
    }

    internal static class IntelEncoding
    {
        internal const byte Vex3 = 0xC4;
        internal const byte VexMap0F38 = 2;
        internal const byte VexNoIndex = 0x40;
        internal const byte VexScalar66 = 1;
        internal const byte VexWide = 0x80;
        internal const byte FusedMultiplyAdd213 = 0xA9;
        internal const int VexRegisterMask = 15;
        internal const int VexSourceShift = 3;
        internal const int VexDestinationShift = 7;
        internal const int VexBaseShift = 5;
        internal const int LowRegisterMask = 7;
        internal const int ExtendedRegister = 8;
        internal const int RegisterLimit32 = 8;
        internal const int RegisterLimit64 = 16;
        internal const int ConditionCount = 16;
        internal const byte Rex = 0x40;
        internal const byte RexW = 0x08;
        internal const byte RexR = 0x04;
        internal const byte RexX = 0x02;
        internal const byte RexB = 0x01;
        internal const byte Escape = 0x0F;
        internal const byte Operand16 = 0x66;
        internal const byte ModRegister = 0xC0;
        internal const byte ModDisp8 = 0x40;
        internal const byte ModDisp32 = 0x80;
        internal const int RegFieldShift = 3;
        internal const int StackAddress = 4;
        internal const int FrameAddress = 5;
        internal const byte StackIndex = 0x24;
        internal const byte MoveImmediate = 0xB8;
        internal const byte MoveRegister = 0x89;
        internal const byte Load = 0x8B;
        internal const byte Address = 0x8D;
        internal const byte Store = 0x89;
        internal const byte StoreByte = 0x88;
        internal const byte ZeroExtendByte = 0xB6;
        internal const byte ZeroExtendWord = 0xB7;
        internal const byte SignExtendByte = 0xBE;
        internal const byte SignExtendWord = 0xBF;
        internal const byte SignExtendDword = 0x63;
        internal const byte Add = 0x01;
        internal const byte Or = 0x09;
        internal const byte And = 0x21;
        internal const byte Subtract = 0x29;
        internal const byte Xor = 0x31;
        internal const byte Compare = 0x39;
        internal const byte CompareMemory = 0x3B;
        internal const byte ByteSwap = 0xC8;
        internal const byte AboveCondition = 7;
        internal const byte Test = 0x85;
        internal const byte Multiply = 0xAF;
        internal const byte Push = 0x50;
        internal const byte Pop = 0x58;
        internal const byte Indirect = 0xFF;
        internal const int CallGroup = 2;
        internal const int JumpGroup = 4;
        internal const byte Jump = 0xE9;
        internal const byte ConditionalJump = 0x80;
        internal const byte SetCondition = 0x90;
        internal const byte Return = 0xC3;
        internal const byte ImmediateGroup = 0x81;
        internal const byte ImmediateGroup8 = 0x83;
        internal const int AddGroup = 0;
        internal const int OrGroup = 1;
        internal const int AndGroup = 4;
        internal const int SubtractGroup = 5;
        internal const int XorGroup = 6;
        internal const int CompareGroup = 7;
        internal const byte UnaryGroup = 0xF7;
        internal const int NotGroup = 2;
        internal const int NegateGroup = 3;
        internal const byte ShiftImmediate = 0xC1;
        internal const byte ShiftCl = 0xD3;
        internal const byte ShiftByteImmediate = 0xC0;
        internal const byte ShiftByteCl = 0xD2;
        internal const byte EqualCondition = 4;
        internal const byte NotEqualCondition = 5;
        internal const byte BelowCondition = 2;
        internal const byte AboveOrEqualCondition = 3;
        internal const byte LessCondition = 12;
        internal const int RotateRightGroup = 1;
        internal const int ShiftLeftGroup = 4;
        internal const int ShiftRightGroup = 5;
        internal const int ShiftArithmeticGroup = 7;
        internal const byte ConditionalMove = 0x40;
        internal const byte SseUnalignedPrefix = 0xF3;
        internal const byte VectorLoad = 0x6F;
        internal const byte VectorStore = 0x7F;
        internal const byte FloatingControl = 0xAE;
        internal const byte Scalar32 = 0xF3;
        internal const byte Scalar64 = 0xF2;
        internal const byte ScalarLoad = 0x10;
        internal const byte ScalarStore = 0x11;
        internal const byte AddFloat = 0x58;
        internal const byte SubtractFloat = 0x5C;
        internal const byte MultiplyFloat = 0x59;
        internal const byte DivideFloat = 0x5E;
        internal const byte SqrtFloat = 0x51;
        internal const byte VectorAnd = 0xDB;
        internal const byte VectorOr = 0xEB;
        internal const byte VectorXor = 0xEF;
        internal const byte BitsToVector = 0x6E;
        internal const byte BitsFromVector = 0x7E;
        internal const byte MoveHighToLow = 0x12;
        internal const byte UnpackLowQuadwords = 0x6C;
        internal const byte RipRelative = 0x05;
        internal const int VectorScratch = 0;
        internal const int SecondVectorScratch = 1;
        internal const int LoadMxcsrGroup = 2;
        internal const int StoreMxcsrGroup = 3;
    }
    internal static class PackedEncoding
    {
        internal const byte Add64 = 0xD4, Subtract64 = 0xFB, MultiplyUnsigned32 = 0xF4;
        internal const byte And = 0xDB, Or = 0xEB, Xor = 0xEF;
        internal const byte ShiftWord = 0x71, ShiftDword = 0x72, ShiftQuadword = 0x73;
        internal const byte ShiftLeft64 = 0xF3, ShiftRight64 = 0xD3;
        internal const int LeftGroup = 6, RightGroup = 2, ArithmeticGroup = 4;
        internal const byte Shuffle = 0x70;
        internal const byte ReverseWords = 0x1B, ReversePairWords = 0xB1;
        internal const byte SwapQuadwords = 0x4E, BroadcastHighDword = 0x55;
        internal const byte Fstp32 = 0xD9, Fstp64 = 0xDD;
        internal const int FstpGroup = 3;
        internal const int Low32Bits = sizeof(uint) * Limits.ByteBits;
        internal const int QuadwordBits = sizeof(ulong) * Limits.ByteBits;
        internal const int QuadwordCountMask = QuadwordBits - 1;
    }

}
