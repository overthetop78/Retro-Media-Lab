namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        private void Memory(int field, Register @base, int displacement, Register? index = null, int scale = 1)
        {
            int b = Reg(@base);
            int shift = scale switch { 1 => 0, 2 => 1, 4 => 2, 8 => 3, _ => throw new ArgumentOutOfRangeException(nameof(scale)) };
            int ix = index.HasValue ? Reg(index.Value) : 4;
            if (index == Register.Esp) throw new ArgumentException("ESP cannot be an index.", nameof(index));
            int mode = displacement == 0 && b != 5 ? 0 : displacement is >= -128 and <= 127 ? 1 : 2;
            bool sib = index.HasValue || b == 4;
            Byte((mode << 6) | (field << 3) | (sib ? 4 : b));
            if (sib) Byte((shift << 6) | (ix << 3) | b);
            if (mode == 1) Byte(displacement);
            else if (mode == 2) _code.WriteUInt32(unchecked((uint)displacement));
        }
        public void Load(Register @base, int displacement, Register destination) { Reg(@base); Reg(destination); Byte(0x8b); Memory(Reg(destination), @base, displacement); }
        public void Store(Register source, Register @base, int displacement) { Reg(source); Reg(@base); Byte(0x89); Memory(Reg(source), @base, displacement); }
        public void LoadIndexed(Register @base, Register index, int scale, int displacement, Register destination)
        {
            Reg(@base); Reg(index); Reg(destination);
            if (index == Register.Esp || scale is not (1 or 2 or 4 or 8)) throw new ArgumentException("Invalid indexed address.");
            Byte(0x8b); Memory(Reg(destination), @base, displacement, index, scale);
        }
    }
}
