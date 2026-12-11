namespace RetroMediaLab.Chips.Controllers.Sega.MCE;

public sealed partial class MceGraphics
{
    public void WriteDot0Byte(uint address, uint data)
        => WriteDotByte(DotBank0, address, data);

    public void WriteDot1Byte(uint address, uint data)
        => WriteDotByte(DotBank1, address, data);

    public void WriteDot0Word(uint address, uint data)
        => WriteDotWord(DotBank0, address, data);

    public void WriteDot1Word(uint address, uint data)
        => WriteDotWord(DotBank1, address, data);

    private void WriteDotByte(
        int bank,
        uint address,
        uint data)
    {
        int offset =
            (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);

        Span<byte> ram = _bus.WordRam[bank].Span;

        int previous = ram[offset];

        int pixel = (int)(data & PixelMask);

        int value = (address & 1) != 0
            ? (previous & HighPixelMask) | pixel
            : (previous & PixelMask) | (pixel << PixelBits);

        int priority =
            (scd_regs[PriorityRegister].Word >> PriorityRegisterShift) & PriorityMask;

        int index =
            (priority << PriorityTableShift) |
            (previous << PreviousPixelTableShift) |
            value;

        ram[offset] = gfx.lut_prio[index];
    }

    private void WriteDotWord(
        int bank,
        uint address,
        uint data)
    {
        int offset =
            (int)(((address >> PackedPixelAddressShift) & DotAddressMask) ^ WordRamByteOrderXor);

        Span<byte> ram = _bus.WordRam[bank].Span;

        int previous = ram[offset];

        int value = (int)(
            (data & PixelMask) |
            ((data >> PixelBits) & HighPixelMask));

        int priority =
            (scd_regs[PriorityRegister].Word >> PriorityRegisterShift) & PriorityMask;

        int index =
            (priority << PriorityTableShift) |
            (previous << PreviousPixelTableShift) |
            value;

        ram[offset] = gfx.lut_prio[index];
    }
}
