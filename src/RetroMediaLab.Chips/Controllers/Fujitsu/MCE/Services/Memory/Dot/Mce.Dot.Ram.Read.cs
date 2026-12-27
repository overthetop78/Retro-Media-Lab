namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadDot0Byte(uint address) => ReadDotByte(WordRamBank0, address);
    public uint ReadDot0Word(uint address) => ReadDotWord(WordRamBank0, address);
    public uint ReadDot1Byte(uint address) => ReadDotByte(WordRamBank1, address);
    public uint ReadDot1Word(uint address) => ReadDotWord(WordRamBank1, address);

    private uint ReadDotWord(int bank, uint address)
    {
        int offset = (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);
        int data = WordRam[bank].Span[offset];
        return (uint)((data & PixelMask) | ((data & HighPixelMask) << PixelBits));
    }

    private uint ReadDotByte(int bank, uint address)
    {
        int offset = (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);
        int data = WordRam[bank].Span[offset];
        return (uint)((address & PackedPixelLaneMask) != 0 ? data & PixelMask : data >> PixelBits);
    }
}
