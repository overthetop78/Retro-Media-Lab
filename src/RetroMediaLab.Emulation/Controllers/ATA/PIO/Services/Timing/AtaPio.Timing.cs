using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using S = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        ObserveImageChange();
        while (ticks > 0 && _delay > 0)
        {
            var elapsed = Math.Min(ticks, _delay);
            ticks -= (int)elapsed;
            _delay -= elapsed;
            if (_delay == 0) ExecuteEvent();
        }
    }

    private void Schedule(AtaPhase phase, bool writing = false)
    {
        _phase = phase;
        Current.Status = C.Busy;
        ScheduleDelay(writing ? Current.WriteLatency : Current.ReadLatency);
    }

    private void ScheduleDelay(int milliseconds) => _delay = Current.Speed == 0 ? 1
        : Math.Max(1, (long)_clock * milliseconds * S.DefaultSpeedPercent
            / C.MillisecondsPerSecond / Current.Speed);
}
