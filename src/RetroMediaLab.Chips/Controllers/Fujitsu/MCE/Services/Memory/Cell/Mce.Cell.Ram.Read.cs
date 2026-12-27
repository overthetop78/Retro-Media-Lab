namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadCell0Byte(uint address) => ReadCellByte(address, WordRamBank0);
    public uint ReadCell0Word(uint address) => ReadCellWord(address, WordRamBank0);
    public uint ReadCell1Byte(uint address) => ReadCellByte(address, WordRamBank1);
    public uint ReadCell1Word(uint address) => ReadCellWord(address, WordRamBank1);

    private uint ReadCellWord(uint address, int bank)
    {
        unchecked
        {
            address = CellAddressTable[(int)((address >> CellTableAddressShift) & CellTableAddressMask)] | (address & CellWordLaneMask);
            return (_wordRam[bank] + (int)address).Cast<ushort>()[0];
        }
    }

    private uint ReadCellByte(uint address, int bank)
    {
        unchecked
        {
            address = CellAddressTable[(int)((address >> CellTableAddressShift) & CellTableAddressMask)] | (address & CellByteLaneMask);
            return _wordRam[bank][(int)(address ^ WordRamByteOrderXor)];
        }
    }
}
