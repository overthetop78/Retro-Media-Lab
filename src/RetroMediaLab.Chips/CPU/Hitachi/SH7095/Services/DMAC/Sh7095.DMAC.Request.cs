using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly bool[] _dreq = new bool[C.DreqChannelCount];

    public ReadOnlySpan<bool> Dreq => _dreq;

    public void SetDreq(int channel, bool asserted)
    {
        if (_dreq[channel] == asserted) return;
        SynchronizePeripherals(); _dreq[channel] = asserted; SchedulePeripheralEvent();
    }
}
