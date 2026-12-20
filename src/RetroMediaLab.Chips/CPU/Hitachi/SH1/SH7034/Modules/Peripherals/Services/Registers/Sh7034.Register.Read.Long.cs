using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private uint ReadOnchipLong(uint address)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEFF)
            return 0;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
            return ReadItuLong(address);
        if (address is >= 0x05FFFF40 and <= 0x05FFFF7E)
            return ReadDmacLong(address);
        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
            return ReadIntcLong(address);
        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
            return ReadUbcLong(address - 0x05FFFF90);
        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return 0;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3 && (address & 1) == 0)
        {
            uint offset = address - 0x05FFFFA0;
            uint high = (uint)BusRegister(offset) << 16;
            return offset == 0x12 ? high : high | BusRegister(offset + 2);
        }

        if (address == 0x05FFFFBC)
            return (uint)_standbyControl << 24;
        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return 0;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD0)
            return ReadPortLong(address - 0x05FFFFC0);
        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return 0;
        if (address == 0x05FFFFEE)
            return (uint)_cascr << 16;
        if (address is >= 0x05FFFFF0 and <= 0x05FFFFFF)
            return 0;
        Debug.Fail($"SH-1 on-chip long read at 0x{address:X8}.");
        return 0;
    }
}
