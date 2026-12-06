namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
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
        private void Byte(int value) => _code.WriteByte(unchecked((byte)value));
        private static int Reg(Register register) => (uint)register < 8 ? (int)register : throw new ArgumentOutOfRangeException(nameof(register));
        private void ModRm(int field, Register operand) => Byte(0xc0 | (field << 3) | Reg(operand));
        public void Move(Register source, Register destination) { Byte(0x89); ModRm(Reg(source), destination); }
        public void MoveImmediate(uint value, Register destination) { Byte(0xb8 + Reg(destination)); _code.WriteUInt32(value); }
    }
}
