namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void WriteInternalByte(int offset, byte value)
    {
        if (offset == 0x1e2 && _busSlave is bool slave) value = (byte)((value & 0x7f) | (slave ? 0x80 : 0));
        if (offset is 0x92 or 0x93)
        {
            WriteCacheControl(value); return;
        }
        if (offset is 0x80 or 0x81) return;
        if (offset == 0x11) { _io[offset] = (byte)((_io[offset] & value & 0x8e) | (value & 1)); UpdateInterrupt(); return; }
        if (offset is 0x14 or 0x15)
        {
            WriteCompareRegister(offset, value);
            return;
        }
        _io[offset] = value;
        if (offset == 3 && (_io[2] & 0x20) != 0) StartSerialTransmission();
        if (offset == 0x107) Divide(false);
        if (offset == 0x117) Divide(true);
        UpdateInterrupt();
    }
}
