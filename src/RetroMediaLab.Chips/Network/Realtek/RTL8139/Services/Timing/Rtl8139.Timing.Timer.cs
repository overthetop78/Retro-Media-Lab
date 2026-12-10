namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static uint ReadTimerCount(Rtl8139State state) =>
        unchecked((uint)((state.ClockEnabled != 0 ? state.Bus.NowNanoseconds - state.TctrBase : state.TctrBase) / PciPeriod));

    private static int NextTimerDelay(Rtl8139State state)
    {
        if (state.TimerInt == 0 || state.ClockEnabled == 0)
            return -1;
        long now = state.Bus.NowNanoseconds;
        const long period = (long)PciPeriod << 32;
        long elapsed = now - state.TctrBase;
        if (elapsed >= period)
            state.TctrBase += elapsed / period * period;
        long deadline = state.TctrBase + (long)state.TimerInt * PciPeriod;
        if (deadline <= now)
            deadline += period;
        state.TimerDeadline = deadline;
        return Math.Max(1, state.Bus.NanosecondsToCycles(deadline - now));
    }

    private static void SetNextTimer(Rtl8139State state)
    {
        if (state.TimerSchedulerId >= 0)
            state.Bus.RequestEvent(state.TimerSchedulerId, NextTimerDelay(state));
    }

    private static int TimerExpired(Rtl8139State state)
    {
        if (state.ClockEnabled == 0 || state.TimerInt == 0)
            return -1;
        // Long host deadlines may be split into several scheduler-sized intervals.
        if (state.Bus.NowNanoseconds < state.TimerDeadline)
            return Math.Max(1, state.Bus.NanosecondsToCycles(state.TimerDeadline - state.Bus.NowNanoseconds));
        state.IntrStatus |= PCSTimeout;
        UpdateIrq(state);
        return NextTimerDelay(state);
    }

    private static void SetClockEnabled(Rtl8139State state, bool enabled)
    {
        if ((state.ClockEnabled != 0) == enabled)
            return;
        // While stopped, TctrBase holds elapsed time, preserving the sub-cycle phase.
        state.TctrBase = state.Bus.NowNanoseconds - state.TctrBase;
        state.ClockEnabled = enabled ? (byte)1 : (byte)0;
        SetNextTimer(state);
    }
}
