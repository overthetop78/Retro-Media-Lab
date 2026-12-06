namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private void Memory(bool load, Register value, Register @base, int offset, int bytes)
        {
            uint size = bytes switch { 1 => 0u, 2 => 1u, 4 => 2u, 8 => 3u, _ => throw new ArgumentOutOfRangeException(nameof(bytes)) };
            if (@base == Register.Zero) throw new ArgumentException("Memory base cannot be ZR.", nameof(@base));
            uint rn = Reg(@base, true), rt = Reg(value);
            if (offset >= 0 && offset % bytes == 0 && offset / bytes <= 4095)
                Word(0x39000000u | (size << 30) | (load ? 0x00400000u : 0) | ((uint)(offset / bytes) << 10) | (rn << 5) | rt);
            else if (offset is >= -256 and <= 255)
                Word(0x38000000u | (size << 30) | (load ? 0x00400000u : 0) | ((unchecked((uint)offset) & 0x1ff) << 12) | (rn << 5) | rt);
            else throw new ArgumentOutOfRangeException(nameof(offset));
        }
        public void Load(Register @base, int offset, Register destination, int bytes = 8) => Memory(true, destination, @base, offset, bytes);
        public void Store(Register source, Register @base, int offset, int bytes = 8) => Memory(false, source, @base, offset, bytes);
    }
}
