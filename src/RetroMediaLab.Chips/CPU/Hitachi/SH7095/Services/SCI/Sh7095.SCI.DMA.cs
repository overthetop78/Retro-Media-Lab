namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public bool SerialReceiveDmaRequest => (_io[2] & 0x40) != 0 && (_io[4] & 0x40) != 0;
    public bool SerialTransmitDmaRequest => (_io[2] & 0x80) != 0 && (_io[4] & 0x80) != 0;

    private bool RequestedDma(int channel) => (_io[0x71 + channel] & 3) switch
    {
        0 => _dreq[channel], 1 => SerialReceiveDmaRequest, 2 => SerialTransmitDmaRequest, _ => false
    };

    private byte ReadSerialDmaData()
    {
        byte data = _io[5]; _io[4] &= 0xbf; _serialStatusRead &= 0xbf;
        UpdateInterrupt(); return data;
    }

    private void WriteSerialDmaData(byte data)
    {
        _io[3] = data; _io[4] &= 0x7b; _serialStatusRead &= 0x7f;
        if ((_io[2] & 0x20) == 0) SetSerialFlags(0x84);
        StartSerialTransmission(); UpdateSerialTransmitDeadline(); UpdateSerialClockSchedule(); UpdateInterrupt();
    }
}
