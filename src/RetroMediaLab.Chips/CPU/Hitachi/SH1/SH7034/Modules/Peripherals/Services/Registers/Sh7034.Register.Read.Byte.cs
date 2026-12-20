using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private byte ReadOnchipByte(uint address)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEBF)
            return 0;
        if (address is >= 0x05FFFEC0 and <= 0x05FFFEC5)
            return ReadSciByte(_sci[0], address - 0x05FFFEC0);
        if (address is >= 0x05FFFEC8 and <= 0x05FFFECD)
            return ReadSciByte(_sci[1], address - 0x05FFFEC8);
        if (address is 0x05FFFEC6 or 0x05FFFEC7 or (>= 0x05FFFECE and <= 0x05FFFEDF))
            return 0;
        if (address is >= 0x05FFFEE0 and <= 0x05FFFEE9)
        {
            uint offset = address - 0x05FFFEE0;
            ushort data = ReadAdcWord(offset & ~1u);
            return (offset & 1) == 0 ? (byte)(data >> 8) : unchecked((byte)data);
        }

        if (address is >= 0x05FFFEEA and <= 0x05FFFEFF)
            return 0;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
            return ReadItuByte(address);
        if (address == 0x05FFFF48)
            return (byte)(_dmaor >> 8);
        if (address == 0x05FFFF49)
            return (byte)_dmaor;
        if (address is >= 0x05FFFF40 and <= 0x05FFFF7F && (address & 0xF)is 0xE or 0xF)
            return (byte)(_dmac[(address - 0x05FFFF40) >> 4].Chcr >> ((address & 1) == 0 ? 8 : 0));
        if (address is >= 0x05FFFF40 and <= 0x05FFFF7F)
            return 0;
        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
            return ReadIntcByte(address);
        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
            return ReadUbcByte(address - 0x05FFFF90);
        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return 0;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3)
            return unchecked((byte)(BusRegister((address - 0x05FFFFA0) & ~1u) >> ((address & 1) == 0 ? 8 : 0)));
        if (address == 0x05FFFFBC)
            return _standbyControl;
        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return 0;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD1)
            return (byte)(PortRegister((address - 0x05FFFFC0) & ~1u) >> ((address & 1) == 0 ? 8 : 0));
        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return 0;
        if (address == 0x05FFFFEE)
            return (byte)(_cascr >> 8);
        if (address == 0x05FFFFEF)
            return unchecked((byte)_cascr);
        if (address is >= 0x05FFFFF0 and <= 0x05FFFFF7)
            return TpcRegister(address - 0x05FFFFF0);
        if (address is >= 0x05FFFFF8 and <= 0x05FFFFFF)
            return 0;
        Debug.Fail($"SH-1 on-chip byte read at 0x{address:X8}.");
        return 0;
    }
}
