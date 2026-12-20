using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool TrySelectDmaTransaction(out Sh7095DmaTransaction transaction)
    {
        transaction = default;
        if ((_io[0x1b3] & 7) != 1) return false;
        int firstChannel = FirstDmaChannel;
        for (int candidate = 0; candidate < Sh7095Constants.DmaChannelCount; candidate++)
        {
            int channel = (firstChannel + candidate) & 1;
            int offset = 0x180 + channel * 16; uint control = Io32(offset + 12);
            if ((control & 3) != 1 || ((control & 0x200) == 0 && !RequestedDma(channel))) continue;
            uint source = Io32(offset), destination = Io32(offset + 4), count = Io32(offset + 8) & 0xffffff;
            if (count == 0) count = 0x1000000;
            int sizeCode = (int)(control >> 10 & 3), alignment = sizeCode == 3 ? 4 : 1 << sizeCode;
            bool single = (control & 8) != 0, toMemory = (control & 0x100) != 0;
            if (single)
            {
                if (_physicalBus is null)
                    throw new NotSupportedException("Single-address DMA requires a physical bus wired to the DACK device.");
                if (sizeCode == 3 || (control & 0x200) != 0 || (_io[0x71 + channel] & 3) != 0)
                    throw new InvalidOperationException("Single-address DMA requires external DREQ and a byte, word or longword transfer.");
                uint address = (toMemory ? destination : source) & Sh7095Constants.PhysicalAddressMask;
                if (address >= 0x08000000 || DecodeBusMemory((int)(address >> 25), (ushort)Io32(0x1e0)) == Sh7095BscMemory.Sdram)
                    throw new InvalidOperationException("Single-address DMA requires external memory other than SDRAM.");
            }
            uint addressed = single ? toMemory ? destination : source : source | destination;
            if ((addressed & (uint)(alignment - 1)) != 0)
            {
                _io[0x1b3] |= 4; _dmaStatusRead &= unchecked((byte)~4);
                return false;
            }
            if (!single && ForbiddenDmaChannel(channel)) continue;
            transaction = new()
            {
                Phase = Sh7095DmaPhase.AwaitingBus, Channel = (byte)channel,
                Source = source, Destination = destination, Remaining = count,
                Control = control, Size = (byte)(sizeCode == 3 ? 16 : alignment), NextEvent = Ticks
            };
            if ((control & 0x240) == 0x40 && (_io[0x71 + channel] & 3) == 0)
            {
                _dreqEdgePending &= (byte)~(1 << channel);
                if ((control & 0x10) != 0) _dreqEdgeBurst |= (byte)(1 << channel);
            }
            return true;
        }
        return false;
    }
}
