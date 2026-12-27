namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteCell0Byte(uint address, uint data) => WriteCellByte(address, data, WordRamBank0);
    public void WriteCell0Word(uint address, uint data) => WriteCellWord(address, data, WordRamBank0);
    public void WriteCell1Byte(uint address, uint data) => WriteCellByte(address, data, WordRamBank1);
    public void WriteCell1Word(uint address, uint data) => WriteCellWord(address, data, WordRamBank1);

    private void WriteCellWord(uint address, uint data, int bank)
    {
        unchecked
        {
            address = CellAddressTable[(int)((address >> CellTableAddressShift) & CellTableAddressMask)] | (address & CellWordLaneMask);
            (_wordRam[bank] + (int)address).Cast<ushort>()[0] = (ushort)data;
        }
    }

    private void WriteCellByte(uint address, uint data, int bank)
    {
        unchecked
        {
            address = CellAddressTable[(int)((address >> CellTableAddressShift) & CellTableAddressMask)] | (address & CellByteLaneMask);
            _wordRam[bank][(int)(address ^ WordRamByteOrderXor)] = (byte)data;
        }
    }
}
