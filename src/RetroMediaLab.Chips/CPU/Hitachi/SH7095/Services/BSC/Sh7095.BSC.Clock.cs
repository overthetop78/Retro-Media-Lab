using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void HoldPhysicalBusClocks(int cycles)
    {
        if (_physicalBus is null || cycles == 0) return;
        ulong stopped = (uint)cycles, previous = Ticks - stopped;
        ref var t = ref _busTransaction;
        if (t.Phase == Sh7095BscPhase.AwaitingBus)
        {
            // External grant signals can change while the on-chip clock is stopped.
            // Reevaluate them on wakeup, without issuing any transfer during the stop.
            t.NextEvent = Ticks;
        }
        else if (t.Phase != Sh7095BscPhase.Idle)
            t.NextEvent += stopped;
        if (_dramReady > previous) _dramReady += stopped;
        for (int i = 0; i < 4; i++)
        {
            if (_sdramReady[i] > previous) _sdramReady[i] += stopped;
            if (_sdramPrechargeAfter[i] > previous) _sdramPrechargeAfter[i] += stopped;
        }
    }
}
