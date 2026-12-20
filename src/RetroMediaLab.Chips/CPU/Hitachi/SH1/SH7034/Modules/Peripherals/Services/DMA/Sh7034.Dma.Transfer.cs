using static RetroMediaLab.Chips.CPU.Hitachi.SH1
    .SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;

internal sealed partial class Sh7034Peripherals<TBus>
{
    private void ExecuteDmaChannel(
        int channelIndex,
        int cycles)
    {
        if (cycles <= 0)
            return;

        ref DmaChannel channel =
            ref _dmac[channelIndex];

        while (cycles-- > 0)
        {
            ushort control = channel.Chcr;

            if ((_dmaor & 7) != 1 ||
                (control & 3) != 1)
            {
                return;
            }

            int mode = (control >> 8) & 0xF;

            if (mode is not (2 or 3))
                return;

            if (!dmaRequest())
                continue;

            control = channel.Chcr;
            bool wordSize = (control & 8) != 0;

            int width = wordSize ? 2 : 1;

            int sourceIncrement =
                ((control >> 12) & 3) switch
                {
                    1 => width,
                    2 => -width,
                    _ => 0
                };

            int destinationIncrement =
                (control >> 14) switch
                {
                    1 => width,
                    2 => -width,
                    _ => 0
                };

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

            if (channel.Tcr != 0)
                continue;

            channel.IsActive = false;
            channel.Chcr |= 2;

            if ((channel.Chcr & 4) != 0)
            {
                int vector = 72 + channelIndex * 2;

                int priority = channelIndex switch
                {
                    0 or 1 => (Iprc >> 12) & 0xF,
                    2 or 3 => (Iprc >> 8) & 0xF,
                    _ => 0
                };

                sendInterrupt(vector, priority);
            }
        }
    }

    public void ExecuteDma(int cycles)
    {
        ExecuteDmaChannel(1, cycles);
    }

    internal void AssertDreq(int channelIndex)
    {
        if (!_dmac[channelIndex].IsActive)
            InitializeDma(channelIndex);

        ExecuteDmaChannel(channelIndex, 1);
    }
}
