using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private void WriteOnchipLong(uint address, uint data)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEFF)
            return;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
        {
            WriteItuLong(address, data);
            return;
        }

        if (address is >= 0x05FFFF40 and <= 0x05FFFF7E)
        {
            WriteDmacLong(address, data);
            return;
        }

        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
        {
            WriteIntcLong(address, data);
            return;
        }

        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
        {
            WriteUbcLong(address - 0x05FFFF90, data);
            return;
        }

        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3)
        {
            uint offset = address - 0x05FFFFA0;
            switch (offset)
            {
                case 0 or 2 or 4 or 6 or 8 or 0xA:
                    BusRegister(offset) = (ushort)(data >> 16);
                    BusRegister(offset + 2) = unchecked((ushort)data);
                    return;
                case 0xC or 0xE or 0x10 or 0x12:
                    return;
            }
        }

        if (address == 0x05FFFFBC)
        {
            _standbyControl = (byte)(data >> 24);
            return;
        }

        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD0)
        {
            WritePortLong(address - 0x05FFFFC0, data);
            return;
        }

        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return;
        if (address == 0x05FFFFEE)
        {
            _cascr = (ushort)(data >> 16);
            return;
        }

        if (address is >= 0x05FFFFF0 and <= 0x05FFFFFF)
            return;
        Debug.Fail($"SH-1 on-chip long write at 0x{address:X8}.");
    }
}
