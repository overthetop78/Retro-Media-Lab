namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void SetNextTimer(Rtl8139State state)
    {
#if RTL8139_TIMER
        const long nanosecondsPerPeriod = (long)PciPeriod << 32;
        Log("entered rtl8139_set_next_tctr_time");
        while (state.TctrBase + nanosecondsPerPeriod <= Rtl8139VirtualTimer.NowNanoseconds)
            state.TctrBase += nanosecondsPerPeriod;
        if (state.TimerInt == 0)
            state.Timer!.Cancel();
        else
        {
            long delta = (long)state.TimerInt * PciPeriod;
            if (state.TctrBase + delta <= Rtl8139VirtualTimer.NowNanoseconds)
                delta += nanosecondsPerPeriod;
            state.Timer!.Schedule(state.TctrBase + delta);
        }
#endif
    }

#if RTL8139_TIMER
    private static void TimerExpired(Rtl8139State state)
    {
        if (state.ClockEnabled == 0)
        {
            Log(">>> timer: clock is not running");
            return;
        }
        state.IntrStatus |= PCSTimeout;
        UpdateIrq(state);
        SetNextTimer(state);
    }
#endif
}
