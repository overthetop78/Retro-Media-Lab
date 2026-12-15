namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteCell0Byte(uint address, uint data) => cell_ram_0_write8(address, data);
    public void WriteCell0Word(uint address, uint data) => cell_ram_0_write16(address, data);
    public void WriteCell1Byte(uint address, uint data) => cell_ram_1_write8(address, data);
    public void WriteCell1Word(uint address, uint data) => cell_ram_1_write16(address, data);
    private void cell_ram_0_write16(uint address, uint data)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellWordLaneMask));
            (_wordRam[(0)] + unchecked((int)(address))).Cast<ushort>()[0] = unchecked((ushort)(data));
        }
    }

    private void cell_ram_1_write16(uint address, uint data)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellWordLaneMask));
            (_wordRam[(1)] + unchecked((int)(address))).Cast<ushort>()[0] = unchecked((ushort)(data));
        }
    }

    private void cell_ram_0_write8(uint address, uint data)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellByteLaneMask));
            _wordRam[(0)][(int)((address ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }

    private void cell_ram_1_write8(uint address, uint data)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellByteLaneMask));
            _wordRam[(1)][(int)((address ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }
}
