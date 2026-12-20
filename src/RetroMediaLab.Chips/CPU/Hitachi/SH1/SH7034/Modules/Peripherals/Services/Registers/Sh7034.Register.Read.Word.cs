using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private ushort ReadOnchipWord(uint address)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEBF)
            return 0;
        if (address is >= 0x05FFFEC0 and <= 0x05FFFEC5)
            return ReadSciWord(_sci[0], address - 0x05FFFEC0);
        if (address is >= 0x05FFFEC8 and <= 0x05FFFECD)
            return ReadSciWord(_sci[1], address - 0x05FFFEC8);
        if (address is 0x05FFFEC6 or 0x05FFFEC7 or (>= 0x05FFFECE and <= 0x05FFFEDF))
            return 0;
        if (address is 0x05FFFEE0 or 0x05FFFEE2 or 0x05FFFEE4 or 0x05FFFEE6 or 0x05FFFEE8)
            return ReadAdcWord(address - 0x05FFFEE0);
        if (address is >= 0x05FFFEEA and <= 0x05FFFEFF)
            return 0;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
            return ReadItuWord(address);
        if (address is >= 0x05FFFF40 and <= 0x05FFFF7E)
            return ReadDmacWord(address);
        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
            return ReadIntcWord(address);
        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
            return ReadUbcWord(address - 0x05FFFF90);
        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return 0;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3 && (address & 1) == 0)
            return BusRegister(address - 0x05FFFFA0);
        if (address == 0x05FFFFBC)
            return (ushort)(_standbyControl << 8);
        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return 0;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD0 && (address & 1) == 0)
            return PortRegister(address - 0x05FFFFC0);
        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return 0;
        if (address == 0x05FFFFEE)
            return _cascr;
        if (address is 0x05FFFFF0 or 0x05FFFFF2 or 0x05FFFFF4 or 0x05FFFFF6)
        {
            uint offset = address - 0x05FFFFF0;
            return (ushort)((TpcRegister(offset) << 8) | TpcRegister(offset + 1));
        }

        if (address is >= 0x05FFFFF8 and <= 0x05FFFFFF)
            return 0;
        Debug.Fail($"SH-1 on-chip word read at 0x{address:X8}.");
        return 0;
    }
}
