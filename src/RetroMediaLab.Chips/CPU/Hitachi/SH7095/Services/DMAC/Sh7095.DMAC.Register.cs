namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte _dmaStatusRead;

    private uint ReadDmaOperation()
    {
        _dmaStatusRead = (byte)(_io[0x1b3] & 6);
        return (uint)(_io[0x1b3] & 15);
    }

    private void WriteDmaOperation(uint value)
    {
        // AE/NMIF can only be cleared after reading them set (manual 9.2.7).
        byte flags = (byte)((_io[0x1b3] & 6) & ~(~value & _dmaStatusRead));
        _io[0x1b3] = (byte)(flags | (value & 9));
        _dmaStatusRead &= flags;
    }
}
