using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;
public sealed partial class Sh7034<TBus>
{
    private void ExecuteDmaChannel(int channelIndex, int cycles)
    {
        for (int i = 0; i < cycles; i++)
        {
            ref DmaChannel channel = ref _dmac[channelIndex];
            int mode = (channel.Chcr >> 8) & 0xF;
            if ((_dmaor & 7) != 1 || (channel.Chcr & 3) != 1)
                return;
            if (mode is not (2 or 3))
                return;
            if (!dmaRequest())
                continue;
            int destinationMode = channel.Chcr >> 14;
            int sourceMode = (channel.Chcr >> 12) & 3;
            bool wordSize = (channel.Chcr & 8) != 0;
            int sourceIncrement = 0;
            int destinationIncrement = 0;
            if (sourceMode == 1)
                sourceIncrement = 2;
            else if (sourceMode == 2)
                sourceIncrement = -2;
            if (destinationMode == 1)
                destinationIncrement = 2;
            else if (destinationMode == 2)
                destinationIncrement = -2;
            if (wordSize)
            {
                ushort value = Read16(channel.Sar);
                Write16(channel.Dar, value);
            }
            else
            {
                byte value = Read8(channel.Sar);
                Write8(channel.Dar, value);
            }

            unchecked
            {
                channel.Sar += (uint)sourceIncrement;
                channel.Dar += (uint)destinationIncrement;
                channel.Tcr--;
            }

            if (channel.Tcr == 0)
            {
                channel.IsActive = false;
                channel.Chcr |= 2;
                if ((channel.Chcr & 4) != 0)
                    sendInterrupt(74, (Iprc >> 12) & 0xF);
            }
        }
    }

    public void ExecuteDma(int cycles) => ExecuteDmaChannel(1, cycles);
    internal void AssertDreq(int channelIndex)
    {
        if (!_dmac[channelIndex].IsActive)
            InitializeDma(channelIndex);
        ExecuteDmaChannel(channelIndex, 1);
    }
}
