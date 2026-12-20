using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private void WriteOnchipByte(uint address, byte data)
    {
        if (address is >= 0x05FFFE00 and <= 0x05FFFEBF)
            return;
        if (address is >= 0x05FFFEC0 and <= 0x05FFFECD)
        {
            WriteSciByte(address - 0x05FFFEC0, data);
            return;
        }

        if (address is >= 0x05FFFECE and <= 0x05FFFEFF)
            return;
        if (address is >= 0x05FFFF00 and <= 0x05FFFF3F)
        {
            WriteItuByte(address, data);
            return;
        }

        if (address is >= 0x05FFFF40 and <= 0x05FFFF7F && (address & 0xF)is 0xE or 0xF)
        {
            ref DmaChannel channel = ref _dmac[(address - 0x05FFFF40) >> 4];
            channel.Chcr = (address & 1) == 0 ? (ushort)((channel.Chcr & 0x00FF) | (data << 8)) : (ushort)((channel.Chcr & 0xFF00) | (data & 0xFD));
            return;
        }

        if (address is >= 0x05FFFF40 and <= 0x05FFFF7F)
            return;
        if (address is >= 0x05FFFF80 and <= 0x05FFFF8F)
        {
            WriteIntcByte(address, data);
            return;
        }

        if (address is >= 0x05FFFF90 and <= 0x05FFFF99)
        {
            WriteUbcByte(address - 0x05FFFF90, data);
            return;
        }

        if (address is >= 0x05FFFF9A and <= 0x05FFFF9F)
            return;
        if (address is >= 0x05FFFFA0 and <= 0x05FFFFB3)
        {
            ref ushort register = ref BusRegister((address - 0x05FFFFA0) & ~1u);
            register = (address & 1) == 0 ? (ushort)((register & 0x00FF) | (data << 8)) : (ushort)((register & 0xFF00) | data);
            return;
        }

        if (address == 0x05FFFFBC)
        {
            _standbyControl = data;
            return;
        }

        if (address is >= 0x05FFFFB4 and <= 0x05FFFFBF)
            return;
        if (address is >= 0x05FFFFC0 and <= 0x05FFFFD1)
        {
            ref ushort register = ref PortRegister((address - 0x05FFFFC0) & ~1u);
            register = (address & 1) == 0 ? (ushort)((register & 0x00FF) | (data << 8)) : (ushort)((register & 0xFF00) | data);
            return;
        }

        if (address is >= 0x05FFFFD2 and <= 0x05FFFFED)
            return;
        if (address == 0x05FFFFEE)
        {
            _cascr = data;
            return;
        }

        if (address == 0x05FFFFEF)
            return;
        if (address is >= 0x05FFFFF0 and <= 0x05FFFFF7)
        {
            TpcRegister(address - 0x05FFFFF0) = data;
            return;
        }

        if (address is >= 0x05FFFFF8 and <= 0x05FFFFFF)
            return;
        Debug.Fail($"SH-1 on-chip byte write at 0x{address:X8}.");
    }
}
