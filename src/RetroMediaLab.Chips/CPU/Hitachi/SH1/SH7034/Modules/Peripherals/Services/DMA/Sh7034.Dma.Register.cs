using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private ushort ReadDmacWord(uint address)
    {
        if (address == 0x05FFFF48)
            return _dmaor;
        ref DmaChannel channel = ref _dmac[(address - 0x05FFFF40) >> 4];
        switch ((address & 0xF))
        {
            case 0:
                return (ushort)(channel.Sar >> 16);
            case 2:
                return (ushort)channel.Sar;
            case 4:
                return (ushort)(channel.Dar >> 16);
            case 6:
                return (ushort)channel.Dar;
            case 8 or 0xC:
                return 0;
            case 0xA:
                return channel.Tcr;
            case 0xE:
                return channel.Chcr;
        }

        Debug.Fail($"SH-1 DMA word read at 0x{address:X8}.");
        return 0;
    }

    private void WriteDmacWord(uint address, ushort data)
    {
        if (address == 0x05FFFF48)
        {
            _dmaor = (ushort)(data & 0xFFF9);
            return;
        }

        ref DmaChannel channel = ref _dmac[(address - 0x05FFFF40) >> 4];
        switch (address & 0xF)
        {
            case 0:
                channel.Sar = (channel.Sar & 0xFFFF) | ((uint)data << 16);
                return;
            case 2:
                channel.Sar = (channel.Sar & 0xFFFF0000) | data;
                return;
            case 4:
                channel.Dar = (channel.Dar & 0xFFFF) | ((uint)data << 16);
                return;
            case 6:
                channel.Dar = (channel.Dar & 0xFFFF0000) | data;
                return;
            case 8 or 0xC:
                return;
            case 0xA:
                channel.Tcr = data;
                return;
            case 0xE:
                channel.Chcr = (ushort)(data & 0xFFFD);
                return;
        }

        Debug.Fail($"SH-1 DMA word write at 0x{address:X8}.");
    }

    private uint ReadDmacLong(uint address)
    {
        if (address == 0x05FFFF48)
            return (uint)_dmaor << 16;
        ref DmaChannel channel = ref _dmac[(address - 0x05FFFF40) >> 4];
        switch ((address & 0xF))
        {
            case 0:
                return channel.Sar;
            case 4:
                return channel.Dar;
            case 8 or 0xC:
                return 0;
            case 0xA:
                return channel.Tcr;
            case 0xE:
                return (uint)channel.Chcr << 16;
        }

        Debug.Fail($"SH-1 DMA long read at 0x{address:X8}.");
        return 0;
    }

    private void WriteDmacLong(uint address, uint data)
    {
        if (address == 0x05FFFF48)
        {
            _dmaor = (ushort)(data & 0xFFF9);
            return;
        }

        ref DmaChannel channel = ref _dmac[(address - 0x05FFFF40) >> 4];
        switch (address & 0xF)
        {
            case 0:
                channel.Sar = data;
                return;
            case 4:
                channel.Dar = data;
                return;
            case 8 or 0xC:
                return;
            case 0xA:
                channel.Tcr = (ushort)data;
                return;
            case 0xE:
                channel.Chcr = (ushort)((data >> 16) & 0xFFFD);
                return;
        }

        Debug.Fail($"SH-1 DMA long write at 0x{address:X8}.");
    }
}
