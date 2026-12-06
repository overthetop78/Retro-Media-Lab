namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private readonly Native.CodeBuffer _code = new();
        private int _unresolved;
        public int Position => _code.Length;
        public ReadOnlySpan<byte> WrittenSpan
        {
            get { if (_unresolved != 0) throw new InvalidOperationException("Unresolved labels."); return _code.WrittenSpan; }
        }
        public byte[] ToArray() => WrittenSpan.ToArray();
        private void Word(uint instruction) => _code.WriteUInt32(instruction);
        private static uint Reg(Register register, bool allowSp = false)
        {
            if ((uint)register > 32 || register == Register.Sp && !allowSp) throw new ArgumentOutOfRangeException(nameof(register));
            return register == Register.Zero ? 31u : (uint)register;
        }
        public void Move(Register source, Register destination, bool wide = true) =>
            Word((wide ? 0xaa0003e0u : 0x2a0003e0u) | (Reg(source) << 16) | Reg(destination));
        public void MoveImmediate(ulong value, Register destination, bool wide = true)
        {
            uint rd = Reg(destination);
            if (!wide && value > uint.MaxValue) throw new ArgumentOutOfRangeException(nameof(value));
            Word((wide ? 0xd2800000u : 0x52800000u) | ((uint)(value & 0xffff) << 5) | rd);
            int chunks = wide ? 4 : 2;
            for (int i = 1; i < chunks; i++)
            {
                uint part = (uint)((value >> (i * 16)) & 0xffff);
                if (part != 0) Word((wide ? 0xf2800000u : 0x72800000u) | ((uint)i << 21) | (part << 5) | rd);
            }
        }
    }
}
