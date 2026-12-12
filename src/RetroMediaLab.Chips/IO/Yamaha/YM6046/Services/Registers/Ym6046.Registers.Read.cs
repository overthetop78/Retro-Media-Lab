namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    public uint Read(uint offset)
    {
        if (offset >= FirstDataRegister && offset <= LastDataRegister)
        {
            uint mask = OutputOnlyBit | _registers[offset + ControlRegisterOffset];
            uint data = _reads[offset - FirstDataRegister]();
            return ((uint)_registers[offset] & mask) | (data & ~mask);
        }
        return _registers[offset];
    }
}
