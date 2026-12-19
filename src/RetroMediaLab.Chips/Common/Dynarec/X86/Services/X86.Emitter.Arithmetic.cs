namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        private static int Op(Arithmetic operation) => (uint)operation < 8 ? (int)operation : throw new ArgumentOutOfRangeException(nameof(operation));
        public void Binary(Arithmetic operation, Register source, Register destination) { int op = Op(operation); Reg(source); Reg(destination); Byte((op << 3) | 1); ModRm(Reg(source), destination); }
        public void BinaryImmediate(Arithmetic operation, int value, Register destination)
        {
            int op = Op(operation); Reg(destination);
            bool compact = value is >= -128 and <= 127;
            Byte(compact ? 0x83 : 0x81); ModRm(op, destination);
            if (compact) Byte(value); else _code.WriteUInt32(unchecked((uint)value));
        }
        public void Test(Register source, Register destination) { Reg(source); Reg(destination); Byte(0x85); ModRm(Reg(source), destination); }
        public void ShiftLeft(Register destination, byte count) { Reg(destination); if (count > 31) throw new ArgumentOutOfRangeException(nameof(count)); Byte(0xc1); ModRm(4, destination); Byte(count); }
        public void ShiftRight(Register destination, byte count, bool arithmetic = false) { Reg(destination); if (count > 31) throw new ArgumentOutOfRangeException(nameof(count)); Byte(0xc1); ModRm(arithmetic ? 7 : 5, destination); Byte(count); }
        public void MultiplySigned(Register source, Register destination) { Reg(source); Reg(destination); Byte(0x0f); Byte(0xaf); ModRm(Reg(destination), source); }
        public void MultiplySignedWide(Register source) { Reg(source); Byte(0xf7); ModRm(5, source); }
    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void DivideInteger32(Register divisor, bool signed)
        {
            Reg(divisor);
            Byte(IntegerDivisionConstants.X86DwordGroup);
            ModRm(signed ? IntegerDivisionConstants.X86SignedGroup
                : IntegerDivisionConstants.X86UnsignedGroup, divisor);
        }

        public void SignExtendIntegerDividend32()
            => Byte(IntegerDivisionConstants.X86SignExtendDividend);
    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            Reg(source);
            Reg(destination);
            Label zero = CreateLabel();
            Label done = CreateLabel();
            Byte(NativeLeadingZerosEncoding.Escape);
            Byte(NativeLeadingZerosEncoding.BitScanReverse);
            Byte(NativeLeadingZerosEncoding.RegisterForm |
                ((int)destination << NativeLeadingZerosEncoding.RegisterShift) | (int)source);
            Jump(zero, Condition.Zero);
            BinaryImmediate(Arithmetic.Xor, NativeLeadingZerosEncoding.HighestWordBit, destination);
            Jump(done);
            Mark(zero);
            MoveImmediate(NativeLeadingZerosEncoding.ZeroResult, destination);
            Mark(done);
        }
    }
}
