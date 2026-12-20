using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    public void SetOutputEnableFallingEdge()
    {
        ref TimerChannel timer = ref _itu.Channels[3];
        if ((timer.Tsr & 2) != 0)
            return;
        if (((timer.Tior >> 4) & 7) != 5)
            return;
        if ((timer.Tier & 2) == 0)
            return;
        timer.Brb = timer.Grb;
        timer.Grb = timer.Tcnt;
        if (((timer.Tcr >> 5) & 3) == 2)
            timer.Tcnt = 0;
        timer.Tsr |= 2;
        sendInterrupt(93, (Iprd >> 8) & 0xF);
    }

    public void AssertTioca(int channel)
    {
        ref TimerChannel timer = ref _itu.Channels[channel];
        if ((timer.Tior & 7) == 5)
        {
            timer.Gra = timer.Tcnt;
            timer.Tsr |= 1;
            if ((timer.Tier & 1) != 0)
            {
                switch (channel)
                {
                    case 0:
                        sendInterrupt(80, (Iprc >> 4) & 0xF);
                        break;
                    case 1:
                        sendInterrupt(84, Iprc & 0xF);
                        break;
                    case 2:
                        sendInterrupt(88, (Iprd >> 12) & 0xF);
                        break;
                    case 3:
                        sendInterrupt(92, (Iprd >> 8) & 0xF);
                        break;
                    case 4:
                        sendInterrupt(96, (Iprd >> 4) & 0xF);
                        break;
                }
            }
        }
    }

    public void AssertTiocb(int channel)
    {
        ref TimerChannel timer = ref _itu.Channels[channel];
        if (((timer.Tior >> 4) & 7) == 5)
        {
            timer.Grb = timer.Tcnt;
            timer.Tsr |= 2;
            if ((timer.Tier & 2) != 0)
            {
                switch (channel)
                {
                    case 0:
                        sendInterrupt(81, (Iprc >> 4) & 0xF);
                        break;
                    case 1:
                        sendInterrupt(85, Iprc & 0xF);
                        break;
                    case 2:
                        sendInterrupt(89, (Iprd >> 12) & 0xF);
                        break;
                    case 3:
                        sendInterrupt(93, (Iprd >> 8) & 0xF);
                        break;
                    case 4:
                        sendInterrupt(97, (Iprd >> 4) & 0xF);
                        break;
                }
            }
        }
    }
}
