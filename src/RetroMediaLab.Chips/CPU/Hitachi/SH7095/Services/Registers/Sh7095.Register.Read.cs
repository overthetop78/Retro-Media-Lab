namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SynchronizeInternalRead(int offset, int size)
    {
        // Gens sh2_io.asm dispatches register reads directly. Only live timer,
        // serial and DMA state needs materializing in this deadline-based model.
        int end = offset + size - 1;
        if ((offset <= 5 && end >= 4) || (offset <= 0x19 && end >= 0x10)
            || (offset <= 0x81 && end >= 0x80) || (offset <= 0x19f && end >= 0x180))
            SynchronizePeripherals();
    }
    private byte ReadInternalByte(int offset)
    {
        if (offset is 0x14 or 0x15) return ReadCompareRegister(offset);
        if (offset is 0x92 or 0x93) return _io[0x92];
        return _io[offset];
    }
}
