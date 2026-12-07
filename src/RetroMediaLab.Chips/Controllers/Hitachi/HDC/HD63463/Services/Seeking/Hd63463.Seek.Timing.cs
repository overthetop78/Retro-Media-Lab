using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int SeekSettlingTicks(int unit)
    {
        var speed = _speeds[unit];
        return speed == 0 ? 1 : (int)Math.Clamp((long)_clock * _latencies[unit] * C.DefaultSpeedPercent
            / C.MillisecondsPerSecond / speed, 1, int.MaxValue);
    }

    private int StepPulseCycles(byte low, int steps)
    {
        var lowCycles = ParallelSeek ? low switch
        {
            0 => C.DefaultParallelStepLowCycles,
            byte.MaxValue => C.FastestStepLowCycles,
            _ => low * C.ParallelStepLowMultiplier + C.ParallelStepLowOffset
        } : low == 0 ? C.DefaultNormalStepLowCycles : (low - 1) * C.NormalStepLowMultiplier + C.NormalStepLowOffset;
        var high = _specification[C.SpecifySectorSize] >> C.StepHighShift;
        var highCycles = ParallelSeek && low == byte.MaxValue ? C.FastestStepHighCycles
            : high == 0 ? C.DefaultStepHighCycles : high * C.StepHighMultiplier + C.StepHighOffset;
        return C.DirectionSetupCycles + steps * (lowCycles + highCycles);
    }
}
