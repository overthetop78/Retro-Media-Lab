using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private long TimeoutClockPeriod => (long)_clock * Hd63463Constants.SearchTimeoutQuantumCycles;

    private void AdvanceSearchClock(int ticks)
    {
        var phase = _timeoutClockPhase + (long)ticks * Hd63463Constants.ControllerClockHz;
        _timeoutClockPhase = phase < TimeoutClockPeriod ? phase : phase % TimeoutClockPeriod;
    }

    private void StartSearchTimeout()
    {
        // Hitachi specifies a one-quantum uncertainty, not an exact microcode
        // phase: TO*80000 <= cycles <= (TO+1)*80000. A free-running prescaler
        // models that interval without coupling it to spindle speed.
        var count = _specification[Hd63463Constants.SpecifyCylinder] >> Hd63463Constants.SearchTimeoutShift;
        var numerator = (long)(count + 1) * TimeoutClockPeriod - _timeoutClockPhase;
        _searchTimeout = (int)Math.Clamp((numerator + Hd63463Constants.ControllerClockHz - 1) / Hd63463Constants.ControllerClockHz, 1, int.MaxValue);
    }
}
