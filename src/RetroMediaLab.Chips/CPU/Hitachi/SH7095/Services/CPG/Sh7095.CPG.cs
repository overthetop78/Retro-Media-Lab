using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095ClockState _clockState;
    public Sh7095ClockState ClockState => _clockState;
    private void ResetClockGenerator() => _clockState = Sh7095ClockState.Running;
}
