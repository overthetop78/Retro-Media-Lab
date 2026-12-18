namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void BinaryLoad(Arithmetic operation, Register @base, int offset, Register destination)
        {
            Byte((Op(operation) << JitEncoding.ArithmeticShift) | JitEncoding.ArithmeticLoad);
            Memory(Reg(destination), @base, offset);
        }
        public void BinaryStore(Arithmetic operation, Register source, Register @base, int offset)
        {
            Byte((Op(operation) << JitEncoding.ArithmeticShift) | JitEncoding.ArithmeticStore);
            Memory(Reg(source), @base, offset);
        }
        private static int ShiftField(Shift shift)
            => shift is Shift.RotateLeft or Shift.RotateRight or Shift.Left or Shift.Right or Shift.ArithmeticRight
                ? (int)shift : throw new ArgumentOutOfRangeException(nameof(shift));
        public void ShiftImmediate(Shift shift, Register destination, byte count)
        {
            if (count > JitEncoding.MaximumShift)
                throw new ArgumentOutOfRangeException(nameof(count));
            Byte(JitEncoding.ShiftImmediate);
            ModRm(ShiftField(shift), destination);
            Byte(count);
        }
        public void ShiftCl(Shift shift, Register destination)
        {
            Byte(JitEncoding.ShiftCl);
            ModRm(ShiftField(shift), destination);
        }
        public void DoubleShiftCl(Register source, Register destination, bool right)
        {
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightCl : JitEncoding.DoubleLeftCl);
            ModRm(Reg(source), destination);
        }
        public void DoubleShiftClMemory(Register source, Register @base, int offset, bool right)
        {
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightCl : JitEncoding.DoubleLeftCl);
            Memory(Reg(source), @base, offset);
        }
        public void DoubleShiftImmediate(Register source, Register destination, byte count, bool right)
        {
            if (count > JitEncoding.MaximumShift)
                throw new ArgumentOutOfRangeException(nameof(count));
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightImmediate : JitEncoding.DoubleLeftImmediate);
            ModRm(Reg(source), destination);
            Byte(count);
        }
        public void SetCondition(Condition condition, Register destination)
        {
            if ((uint)condition > (uint)Condition.Greater || Reg(destination) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.SetCondition + (int)condition);
            ModRm(0, destination);
        }
        public void ZeroExtendByte(Register source, Register destination)
        {
            if (Reg(source) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(source));
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.ZeroExtendByte);
            ModRm(Reg(destination), source);
        }
        public void LoadUnsigned(Register @base, int offset, Register destination, int bytes)
        {
            if (bytes == sizeof(uint))
            {
                Load(@base, offset, destination);
                return;
            }
            if (bytes is not (sizeof(byte) or sizeof(ushort)))
                throw new ArgumentOutOfRangeException(nameof(bytes));
            Byte(InstructionEncoding.Escape);
            Byte(bytes == sizeof(byte) ? JitEncoding.ZeroExtendByte : JitEncoding.ZeroExtendWord);
            Memory(Reg(destination), @base, offset);
        }
        public void StoreSized(Register source, Register @base, int offset, int bytes)
        {
            if (bytes is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)) ||
                bytes == sizeof(byte) && Reg(source) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(bytes));
            if (bytes == sizeof(ushort))
                Byte(JitEncoding.OperandWord);
            Byte(bytes == sizeof(byte) ? JitEncoding.MoveByteStore : JitEncoding.MoveStore);
            Memory(Reg(source), @base, offset);
        }
        public void Complement(Register destination)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.ComplementField, destination);
        }
        public void Negate(Register destination)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.NegateField, destination);
        }
        public void MultiplyUnsigned(Register source)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.MultiplyField, source);
        }
        public void MultiplyUnsignedMemory(Register @base, int offset)
        {
            Byte(JitEncoding.Unary);
            Memory(JitEncoding.MultiplyField, @base, offset);
        }
        public void MultiplySignedMemory(Register @base, int offset, Register destination)
        {
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.MultiplySigned);
            Memory(Reg(destination), @base, offset);
        }
        public void Exchange(Register first, Register second)
        {
            Byte(JitEncoding.Exchange);
            ModRm(Reg(first), second);
        }
        public void SwapBytes(Register destination)
        {
            Byte(InstructionEncoding.Escape);
            Byte(InstructionEncoding.ByteSwap + Reg(destination));
        }
    }
}
