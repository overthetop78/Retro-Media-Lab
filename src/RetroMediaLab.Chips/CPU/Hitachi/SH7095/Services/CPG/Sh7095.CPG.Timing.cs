using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    /// <summary>Apply a batch of CKIO clocks (modes 4–6 are 1:1). No clocks means no progression.</summary>
    public int AdvanceClockInput(int clocks)
    {
        if (clocks < 0) throw new ArgumentOutOfRangeException(nameof(clocks));
        return Execute(clocks);
    }

    private void BeginClockPauseWakeup()
    {
        if (_clockState == Sh7095ClockState.Paused) _clockState = Sh7095ClockState.Stabilizing;
    }

    private void CompleteClockPauseWakeup()
    {
        if (_clockState != Sh7095ClockState.Stabilizing) return;
        _clockState = Sh7095ClockState.Running;
        ClockPauseAcknowledgeChanged?.Invoke(true);
    }
}
