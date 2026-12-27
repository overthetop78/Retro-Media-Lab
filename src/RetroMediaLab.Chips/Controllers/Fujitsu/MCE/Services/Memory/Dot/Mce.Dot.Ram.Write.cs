namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteDot0Byte(uint address, uint data) => WriteDotByte(WordRamBank0, address, data);
    public void WriteDot1Byte(uint address, uint data) => WriteDotByte(WordRamBank1, address, data);
    public void WriteDot0Word(uint address, uint data) => WriteDotWord(WordRamBank0, address, data);
    public void WriteDot1Word(uint address, uint data) => WriteDotWord(WordRamBank1, address, data);
    private void WriteDotByte(int bank, uint address, uint data)
    {
        int offset = (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);
        Span<byte> ram = WordRam[bank].Span;
        int previous = ram[offset];
        int pixel = (int)(data & PixelMask);
        int value = (address & PackedPixelLaneMask) != 0 ? (previous & HighPixelMask) | pixel : (previous & PixelMask) | (pixel << PixelBits);
        int priority = (_registers[PriorityRegister].Word >> PriorityRegisterShift) & PriorityMask;
        int index = (priority << PriorityTableShift) | (previous << PreviousPixelTableShift) | value;
        ram[offset] = PixelPriorityTable[index];
    }

    private void WriteDotWord(int bank, uint address, uint data)
    {
        int offset = (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);
        Span<byte> ram = WordRam[bank].Span;
        int previous = ram[offset];
        int value = (int)((data & PixelMask) | ((data >> PixelBits) & HighPixelMask));
        int priority = (_registers[PriorityRegister].Word >> PriorityRegisterShift) & PriorityMask;
        int index = (priority << PriorityTableShift) | (previous << PreviousPixelTableShift) | value;
        ram[offset] = PixelPriorityTable[index];
    }
}
