namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool SynchronizeInternalRead(int offset, int size)
    {
        // Gens sh2_io.asm dispatches register reads directly. Only live timer,
        // serial and DMA state needs materializing in this deadline-based model.
        int end = offset + size - 1;
        uint generation = _signalGeneration;
        if (offset <= 0x11f && end >= 0x100) return WaitForDivision();
        if ((offset <= 5 && end >= 0) || (offset <= 0x19 && end >= 0x10)
            || (offset <= 0x83 && end >= 0x80) || (offset <= 0x19f && end >= 0x180))
            SynchronizePeripherals();
        return generation == _signalGeneration;
    }
    private byte ReadInternalByte(int offset)
    {
        if (offset == 0xe0) return (byte)((_io[offset] & 1) | (_nmiInput ? 0x80 : 0));
        if (offset == 4) return ReadSerialStatus();
        if (offset == 0x80)
        {
            byte status = _io[0x80];
            _watchdogOverflowRead = (status & 0x80) != 0;
            return (byte)(status | 0x18);
        }
        if (offset == 0x83)
        {
            byte status = (byte)(_io[0x83] | 0x1f);
            _watchdogResetRead = (status & 0x80) != 0;
            return status;
        }
        if (offset is 0x14 or 0x15) return ReadCompareRegister(offset);
        if (offset is 0x92 or 0x93) return _io[0x92];
        return _io[offset];
    }
}
