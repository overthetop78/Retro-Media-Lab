namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadCell0Byte(uint address) => cell_ram_0_read8(address);
    public uint ReadCell0Word(uint address) => cell_ram_0_read16(address);
    public uint ReadCell1Byte(uint address) => cell_ram_1_read8(address);
    public uint ReadCell1Word(uint address) => cell_ram_1_read16(address);
    private uint cell_ram_0_read16(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellWordLaneMask));
            return unchecked((uint)((_wordRam[(0)] + unchecked((int)(address))).Cast<ushort>()[0]));
        }
    }

    private uint cell_ram_1_read16(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellWordLaneMask));
            return unchecked((uint)((_wordRam[(1)] + unchecked((int)(address))).Cast<ushort>()[0]));
        }
    }

    private uint cell_ram_0_read8(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellByteLaneMask));
            return unchecked((uint)(_wordRam[(0)][(int)((address ^ unchecked((uint)(1))))]));
        }
    }

    private uint cell_ram_1_read8(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(CellAddressTable[(int)(((address >> 2) & CellTableAddressMask))])) | (address & CellByteLaneMask));
            return unchecked((uint)(_wordRam[(1)][(int)((address ^ unchecked((uint)(1))))]));
        }
    }
}
