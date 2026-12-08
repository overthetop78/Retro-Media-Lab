using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void ResetRegisters(Sh7095ResetType type)
    {
        if (type == Sh7095ResetType.PowerOn)
        {
            Array.Clear(_io);
            ResetBsc();
        }
        else
        {
            // Preserve BSC and the modeled UBC words. Actual UBC values after manual reset are unspecified (table 6.1).
            Array.Clear(_io, 0, 0x140);
            Array.Clear(_io, 0x14a, 0x160 - 0x14a);
            Array.Clear(_io, 0x16a, 0x170 - 0x16a);
            Array.Clear(_io, 0x17a, 0x1e0 - 0x17a);
        }
        _io[0x80] = 0x18;
        _watchdogOverflowRead = _watchdogResetRead = false;
        _io[0x83] = 0x1f;
        _io[0x03] = 0xff;
        _io[0x04] = 0x84;
        _io[0x01] = 0xff;
        _io[0x10] = 0x01;
        _io[0x17] = 0xe0;
    }
}
