namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        private static void Arithmetic(X64.Arithmetic operation)
        {
            if (operation > X64.Arithmetic.Compare) throw new ArgumentOutOfRangeException(nameof(operation));
        }
        private void RegisterOperation(int opcode, X64.Register source, X64.Register destination, X64.Width width)
        {
            Prefix(width, source, destination);
            Byte(Sized(opcode, width));
            Byte(0xc0 | ((Encoded(source) & 7) << 3) | (Encoded(destination) & 7));
        }
        public void Move(X64.Register source, X64.Register destination, X64.Width width) =>
            RegisterOperation(0x88, source, destination, width);
        public void Binary(X64.Arithmetic operation, X64.Register source, X64.Register destination, X64.Width width)
        {
            Arithmetic(operation);
            RegisterOperation((int)operation << 3, source, destination, width);
        }
        public void Test(X64.Register source, X64.Register destination, X64.Width width) =>
            RegisterOperation(0x84, source, destination, width);
        public void MoveImmediate(long value, X64.Register destination, X64.Width width)
        {
            Prefix(width, null, destination);
            int register = Encoded(destination) & 7;
            bool signed32 = width == X64.Width.Qword && value is >= int.MinValue and <= int.MaxValue;
            if (signed32) { Byte(0xc7); Byte(0xc0 | register); }
            else Byte((width == X64.Width.Byte ? 0xb0 : 0xb8) | register);
            Integer(unchecked((ulong)value), width == X64.Width.Qword && !signed32 ? 8 : ImmediateBytes(width));
        }
        public void BinaryImmediate(X64.Arithmetic operation, int value, X64.Register destination, X64.Width width)
        {
            Arithmetic(operation); Prefix(width, null, destination);
            bool small = width is X64.Width.Dword or X64.Width.Qword && value is >= -128 and <= 127;
            if (destination == X64.Register.Rax && !small)
                Byte(Sized(((int)operation << 3) | 4, width));
            else
            {
                Byte(small ? 0x83 : Sized(0x80, width));
                Byte(0xc0 | ((int)operation << 3) | (Encoded(destination) & 7));
            }
            Integer(unchecked((uint)value), small ? 1 : ImmediateBytes(width));
        }
        public void MoveExtend(X64.Register source, X64.Register destination,
            X64.Width sourceWidth, X64.Width destinationWidth, bool signed)
        {
            if (sourceWidth >= destinationWidth || destinationWidth > X64.Width.Qword)
                throw new ArgumentException("An extension must increase the operand width.");
            if (High(destination)) throw new ArgumentException("Cannot extend to a high byte register.");
            if (sourceWidth == X64.Width.Dword)
            {
                if (!signed) { Move(source, destination, X64.Width.Dword); return; }
                Prefix(destinationWidth, destination, source);
                Byte(0x63);
            }
            else
            {
                // Prefix width describes the destination, but REX constraints also apply
                // to a byte source such as SPL or AH.
                if (sourceWidth == X64.Width.Byte && High(source))
                {
                    if (destinationWidth == X64.Width.Qword || (int)destination >= 8)
                        throw new ArgumentException("High byte source cannot be encoded with REX.");
                    if (destinationWidth == X64.Width.Word) Byte(0x66);
                }
                else
                {
                    Prefix(destinationWidth, destination, source);
                    if (sourceWidth == X64.Width.Byte && source is >= X64.Register.Rsp and <= X64.Register.Rdi
                        && destinationWidth != X64.Width.Qword && (int)destination < 8)
                        Byte(0x40);
                }
                Byte(0x0f); Byte((signed ? 0xbe : 0xb6) | (sourceWidth == X64.Width.Word ? 1 : 0));
            }
            Byte(0xc0 | (((int)destination & 7) << 3) | (Encoded(source) & 7));
        }
        public void Shift(X64.Shift operation, byte count, X64.Register destination, X64.Width width)
        {
            if ((int)operation is 6 or > 7) throw new ArgumentOutOfRangeException(nameof(operation));
            Prefix(width, null, destination); Byte(Sized(0xc0, width));
            Byte(0xc0 | ((int)operation << 3) | (Encoded(destination) & 7)); Byte(count);
        }
        public void ShiftByCl(X64.Shift operation, X64.Register destination, X64.Width width)
        {
            if ((int)operation is 6 or > 7) throw new ArgumentOutOfRangeException(nameof(operation));
            Prefix(width, null, destination); Byte(Sized(0xd2, width));
            Byte(0xc0 | ((int)operation << 3) | (Encoded(destination) & 7));
        }
        private static void Wide(X64.Width width)
        {
            if (width is < X64.Width.Word or > X64.Width.Qword)
                throw new ArgumentOutOfRangeException(nameof(width), "Instruction requires 16, 32 or 64 bits.");
        }
        private static void UnaryOperation(X64.Unary operation)
        {
            if (operation is < X64.Unary.Complement or > X64.Unary.DivideSigned)
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
        public void Unary(X64.Unary operation, X64.Register operand, X64.Width width)
        {
            UnaryOperation(operation); Prefix(width, null, operand);
            Byte(Sized(0xf6, width)); Byte(0xc0 | ((int)operation << 3) | (Encoded(operand) & 7));
        }
        public void UnaryMemory(X64.Unary operation, X64.Register @base, int displacement, X64.Width width)
        {
            UnaryOperation(operation); Prefix(width, null, @base, true);
            Byte(Sized(0xf6, width)); Memory((int)operation, @base, displacement);
        }
        public void MultiplySigned(X64.Register source, X64.Register destination, X64.Width width)
        {
            Wide(width); Prefix(width, destination, source);
            Byte(0x0f); Byte(0xaf); Byte(0xc0 | ((Encoded(destination) & 7) << 3) | (Encoded(source) & 7));
        }
        public void MultiplySignedMemory(X64.Register @base, int displacement, X64.Register destination, X64.Width width)
        {
            Wide(width); Prefix(width, destination, @base, true);
            Byte(0x0f); Byte(0xaf); Memory(Encoded(destination), @base, displacement);
        }
        public void MultiplyImmediate(int value, X64.Register source, X64.Register destination, X64.Width width)
        {
            Wide(width); Prefix(width, destination, source);
            bool small = width is X64.Width.Dword or X64.Width.Qword && value is >= -128 and <= 127;
            Byte(small ? 0x6b : 0x69); Byte(0xc0 | ((Encoded(destination) & 7) << 3) | (Encoded(source) & 7));
            Integer(unchecked((uint)value), small ? 1 : ImmediateBytes(width));
        }
        public void SignExtendDividend(X64.Width width)
        {
            Wide(width);
            if (width == X64.Width.Word) Byte(0x66);
            if (width == X64.Width.Qword) Byte(0x48);
            Byte(0x99); // CWD/CDQ/CQO.
        }
        public void Exchange(X64.Register source, X64.Register destination, X64.Width width) =>
            RegisterOperation(0x86, source, destination, width);
        public void TestImmediate(int value, X64.Register destination, X64.Width width)
        {
            Prefix(width, null, destination);
            if (destination == X64.Register.Rax) Byte(Sized(0xa8, width));
            else { Byte(Sized(0xf6, width)); Byte(0xc0 | (Encoded(destination) & 7)); }
            Integer(unchecked((uint)value), ImmediateBytes(width));
        }
        public void TestMemoryImmediate(int value, X64.Register @base, int displacement, X64.Width width)
        {
            Prefix(width, null, @base, true); Byte(Sized(0xf6, width)); Memory(0, @base, displacement);
            Integer(unchecked((uint)value), ImmediateBytes(width));
        }
        private static void BitOperation(X64.Bit operation, X64.Width width)
        {
            Wide(width);
            if (operation > X64.Bit.Complement) throw new ArgumentOutOfRangeException(nameof(operation));
        }
        public void BitImmediate(X64.Bit operation, byte bit, X64.Register destination, X64.Width width)
        {
            BitOperation(operation, width);
            if (High(destination))
            {
                Register(destination);
                destination = (X64.Register)((int)destination - (int)X64.Register.Ah);
                bit = unchecked((byte)(bit + 8));
            }
            Prefix(width, null, destination); Byte(0x0f); Byte(0xba);
            Byte(0xc0 | (((int)operation + 4) << 3) | (Encoded(destination) & 7)); Byte(bit);
        }
        public void BitRegister(X64.Bit operation, X64.Register bit, X64.Register destination, X64.Width width)
        {
            BitOperation(operation, width); Prefix(width, bit, destination);
            Byte(0x0f); Byte(0xa3 | ((int)operation << 3));
            Byte(0xc0 | ((Encoded(bit) & 7) << 3) | (Encoded(destination) & 7));
        }
        public void BitMemoryImmediate(X64.Bit operation, byte bit, X64.Register @base,
            int displacement, X64.Width width)
        {
            BitOperation(operation, width); Prefix(width, null, @base, true);
            Byte(0x0f); Byte(0xba); Memory((int)operation + 4, @base, displacement); Byte(bit);
        }
        public void BitMemoryRegister(X64.Bit operation, X64.Register bit, X64.Register @base,
            int displacement, X64.Width width)
        {
            BitOperation(operation, width); Prefix(width, bit, @base, true);
            Byte(0x0f); Byte(0xa3 | ((int)operation << 3)); Memory(Encoded(bit), @base, displacement);
        }
        public void SwapWordBytes(X64.Register register) => Shift(X64.Shift.RotateRight, 8, register, X64.Width.Word);
        public void SwapLongWords(X64.Register register) => Shift(X64.Shift.RotateLeft, 16, register, X64.Width.Dword);
    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            if ((uint)source >= 16 || (uint)destination >= 16) throw new ArgumentOutOfRangeException();
            Prefix(Width.Dword, destination, source);
            Byte(NativeLeadingZerosEncoding.Escape);
            Byte(NativeLeadingZerosEncoding.BitScanReverse);
            Byte(NativeLeadingZerosEncoding.RegisterForm |
                (((int)destination & NativeLeadingZerosEncoding.RegisterMask) << NativeLeadingZerosEncoding.RegisterShift) |
                ((int)source & NativeLeadingZerosEncoding.RegisterMask));
            int zero = ReserveJump(X64.Condition.Zero);
            BinaryImmediate(X64.Arithmetic.Xor, NativeLeadingZerosEncoding.HighestWordBit, destination, Width.Dword);
            int done = ReserveJump();
            PatchJump(zero, Position);
            MoveImmediate(NativeLeadingZerosEncoding.ZeroResult, destination, Width.Dword);
            PatchJump(done, Position);
        }
    }
}
