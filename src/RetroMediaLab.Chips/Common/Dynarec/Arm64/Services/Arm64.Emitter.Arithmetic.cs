namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private void Three(uint instruction, Register left, Register right, Register destination, bool wide) =>
            Word(instruction | (wide ? 0x80000000u : 0) | (Reg(right) << 16) | (Reg(left) << 5) | Reg(destination));
        public void Add(Register left, Register right, Register destination, bool wide = true, bool flags = false) => Three(flags ? 0x2b000000u : 0x0b000000u, left, right, destination, wide);
        public void Subtract(Register left, Register right, Register destination, bool wide = true, bool flags = false) => Three(flags ? 0x6b000000u : 0x4b000000u, left, right, destination, wide);
        public void And(Register left, Register right, Register destination, bool wide = true) => Three(0x0a000000, left, right, destination, wide);
        public void Or(Register left, Register right, Register destination, bool wide = true) => Three(0x2a000000, left, right, destination, wide);
        public void Xor(Register left, Register right, Register destination, bool wide = true) => Three(0x4a000000, left, right, destination, wide);
        public void Multiply(Register left, Register right, Register destination, bool wide = true) => Three(0x1b007c00, left, right, destination, wide);
        public void Compare(Register left, Register right, bool wide = true) => Subtract(left, right, Register.Zero, wide, true);
        public void AddImmediate(Register source, ushort immediate, Register destination, bool wide = true, bool subtract = false)
        {
            if (immediate > 4095) throw new ArgumentOutOfRangeException(nameof(immediate));
            if (source == Register.Zero || destination == Register.Zero) throw new ArgumentException("This encoding uses SP, not ZR.");
            Word((wide ? 0x91000000u : 0x11000000u) | (subtract ? 0x40000000u : 0) | ((uint)immediate << 10) | (Reg(source, true) << 5) | Reg(destination, true));
        }
        public void ShiftRight(Register source, int count, Register destination, bool wide = true, bool arithmetic = false)
        {
            int bits = wide ? 64 : 32;
            if ((uint)count >= bits) throw new ArgumentOutOfRangeException(nameof(count));
            uint opcode = arithmetic ? (wide ? 0x93400000u : 0x13000000u) : (wide ? 0xd3400000u : 0x53000000u);
            Word(opcode | ((uint)count << 16) | ((uint)(bits - 1) << 10) | (Reg(source) << 5) | Reg(destination));
        }
        public void ShiftLeft(Register source, int count, Register destination, bool wide = true)
        {
            int bits = wide ? 64 : 32;
            if ((uint)count >= bits) throw new ArgumentOutOfRangeException(nameof(count));
            Word((wide ? 0xd3400000u : 0x53000000u) | ((uint)((bits - count) & (bits - 1)) << 16) | ((uint)(bits - count - 1) << 10) | (Reg(source) << 5) | Reg(destination));
        }
    }
}

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void DivideInteger(Register left, Register right, Register destination,
            bool signed, bool wide = false)
            => Three(signed ? IntegerDivisionConstants.Arm64Signed
                : IntegerDivisionConstants.Arm64Unsigned, left, right, destination, wide);
    }
}

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            if ((uint)source >= 31 || (uint)destination >= 31) throw new ArgumentOutOfRangeException();
            Word(NativeLeadingZerosEncoding.ArmCountLeadingZerosWord |
                ((uint)source << NativeLeadingZerosEncoding.ArmSourceShift) | (uint)destination);
        }
    }
}
