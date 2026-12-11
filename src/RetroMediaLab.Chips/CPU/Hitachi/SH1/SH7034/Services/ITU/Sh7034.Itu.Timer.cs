using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;
public sealed partial class Sh7034<TBus>
{
    private static ushort UpdateTcntFraction(ref TimerChannel timer, int cycles, int division)
    {
        int remainder = 0;
        timer.TcntFraction = unchecked((byte)(timer.TcntFraction + cycles % division));
        if (timer.TcntFraction >= division)
        {
            remainder = 1;
            timer.TcntFraction -= (byte)division;
        }

        return unchecked((ushort)(timer.Tcnt + cycles / division + remainder));
    }

    private static ushort UpdateTcntFast(ref TimerChannel timer, int cycles)
    {
        switch (timer.Tcr & 7)
        {
            case 0:
                return unchecked((ushort)(timer.Tcnt + cycles));
            case 1:
                return UpdateTcntFraction(ref timer, cycles, 2);
            case 2:
                return UpdateTcntFraction(ref timer, cycles, 4);
            case 3:
                return UpdateTcntFraction(ref timer, cycles, 8);
        }

        Debug.Fail("Unsupported SH-1 timer clock source.");
        return 0;
    }

    private static bool CheckGrRange(ushort gr, ushort oldTcnt, ushort newTcnt)
    {
        if (newTcnt < oldTcnt)
            return gr >= oldTcnt || gr <= newTcnt;
        return gr >= oldTcnt && gr <= newTcnt;
    }

    internal void TickTimerFast(int channel, int cycles)
    {
        ref TimerChannel timer = ref _itu.Channels[channel];
        ushort oldTcnt = timer.Tcnt;
        ushort newTcnt = 0;
        bool counting = (_itu.Tstr & (1 << channel)) != 0;
        if (counting)
            newTcnt = UpdateTcntFast(ref timer, cycles);
        bool graMatch = CheckGrRange(timer.Gra, oldTcnt, newTcnt);
        bool grbMatch = CheckGrRange(timer.Grb, oldTcnt, newTcnt);
        if (counting && (timer.Tier & 4) != 0 && newTcnt < oldTcnt && channel == 4)
            sendInterrupt(98, (Iprd >> 4) & 0xF);
        if (graMatch)
        {
            switch (timer.Tior & 7)
            {
                case 0:
                    timer.Tsr |= 1;
                    if (((timer.Tcr >> 5) & 3) == 1)
                        newTcnt = 0;
                    if ((timer.Tier & 1) != 0)
                        sendInterrupt(96, (Iprd >> 4) & 0xF);
                    break;
                case 1:
                    timer.Tsr &= 0xFD;
                    break;
                case 2:
                    timer.Tsr |= 2;
                    break;
            }
        }

        if (grbMatch)
        {
            switch ((timer.Tior >> 4) & 7)
            {
                case 0:
                    timer.Tsr |= 2;
                    if (((timer.Tcr >> 5) & 3) == 2)
                        newTcnt = 0;
                    if ((timer.Tier & 2) != 0)
                        sendInterrupt(97, (Iprd >> 4) & 0xF);
                    break;
                case 1:
                    timer.Tsr &= 0xFD;
                    break;
                case 2:
                    timer.Tsr |= 2;
                    break;
            }
        }

        timer.Tcnt = newTcnt;
    }
}
