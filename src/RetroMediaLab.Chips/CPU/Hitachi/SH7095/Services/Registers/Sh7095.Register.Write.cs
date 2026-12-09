namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void WriteInternalByte(int offset, byte value)
    {
        if (offset is >= 0x100 and <= 0x11f) return;
        if (offset is >= 0x180 and <= 0x19f or >= 0x1a0 and <= 0x1a3 or >= 0x1a8 and <= 0x1ab or >= 0x1b0 and <= 0x1b3) return;
        if (offset == 0x91) { WriteStandbyControl(value); return; }
        if (offset is 0x71 or 0x72) { _io[offset] = (byte)(value & 3); return; }
        if (offset <= 5) { WriteSerialRegister(offset, value); return; }
        // BSC accepts only protected 32-bit writes, handled before byte decomposition.
        if (offset is >= 0x1e0 and <= 0x1fb) return;
        if (offset is 0x92 or 0x93)
        {
            WriteCacheControl(value); return;
        }
        if (offset is >= 0x80 and <= 0x83) return;
        if (offset == 0x11) { _io[offset] = (byte)((_io[offset] & value & 0x8e) | (value & 1)); UpdateInterrupt(); return; }
        if (offset is 0x14 or 0x15)
        {
            WriteCompareRegister(offset, value);
            return;
        }
        if (TryWriteInterruptRegister(offset, value)) return;
        if (offset == 0x16)
        {
            byte previous = _io[0x16];
            _io[0x16] = value;
            // Explicit emulation phase policy; silicon behavior is not established.
            if (((previous ^ value) & 3) != 0) _frtRemainder = 0;
            return;
        }
        _io[offset] = value;
        UpdateInterrupt();
    }
}
