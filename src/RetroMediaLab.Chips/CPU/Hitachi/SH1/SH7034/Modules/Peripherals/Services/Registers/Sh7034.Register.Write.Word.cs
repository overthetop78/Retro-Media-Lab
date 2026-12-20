using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private void WriteOnchipWord(uint address, ushort data)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEBF)
            return;
        if (address is >= 0x05FFFEC0 and <= 0x05FFFEC5)
        {
            WriteSciWord(ref _sci[0], address - 0x05FFFEC0, data);
            return;
        }

        if (address is >= 0x05FFFEC8 and <= 0x05FFFECD)
        {
            WriteSciWord(ref _sci[1], address - 0x05FFFEC8, data);
            return;
        }

        if (address is 0x05FFFEC6 or 0x05FFFEC7 or (>= 0x05FFFECE and <= 0x05FFFEFF))
            return;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
        {
            WriteItuWord(address, data);
            return;
        }

        if (address is >= 0x05FFFF40 and <= 0x05FFFF7E)
        {
            WriteDmacWord(address, data);
            return;
        }

        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
        {
            WriteIntcWord(address, data);
            return;
        }

        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
        {
            WriteUbcWord(address - 0x05FFFF90, data);
            return;
        }

        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3 && (address & 1) == 0)
        {
            BusRegister(address - 0x05FFFFA0) = data;
            return;
        }

        if (address == 0x05FFFFBC)
        {
            _standbyControl = (byte)(data >> 8);
            return;
        }

        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD0 && (address & 1) == 0)
        {
            PortRegister(address - 0x05FFFFC0) = data;
            return;
        }

        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return;
        if (address == 0x05FFFFEE)
        {
            _cascr = data;
            return;
        }

        if (address is 0x05FFFFF0 or 0x05FFFFF2 or 0x05FFFFF4 or 0x05FFFFF6)
        {
            uint offset = address - 0x05FFFFF0;
            TpcRegister(offset) = (byte)(data >> 8);
            TpcRegister(offset + 1) = unchecked((byte)data);
            return;
        }

        if (address is >= 0x05FFFFF8 and <= 0x05FFFFFF)
            return;
        Debug.Fail($"SH-1 on-chip word write at 0x{address:X8}.");
    }
}
