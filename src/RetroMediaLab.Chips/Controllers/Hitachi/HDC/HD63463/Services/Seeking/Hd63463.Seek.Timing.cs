using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int SeekSettlingTicks(int unit)
    {
        var speed = _speeds[unit];
        return speed == 0 ? 1 : (int)Math.Clamp((long)_clock * _latencies[unit] * Hd63463Constants.DefaultSpeedPercent
            / Hd63463Constants.MillisecondsPerSecond / speed, 1, int.MaxValue);
    }

    private int StepPulseCycles(byte low, int steps)
    {
        var lowCycles = ParallelSeek ? low switch
        {
            0 => Hd63463Constants.DefaultParallelStepLowCycles,
            byte.MaxValue => Hd63463Constants.FastestStepLowCycles,
            _ => low * Hd63463Constants.ParallelStepLowMultiplier + Hd63463Constants.ParallelStepLowOffset
        } : low == 0 ? Hd63463Constants.DefaultNormalStepLowCycles : (low - 1) * Hd63463Constants.NormalStepLowMultiplier + Hd63463Constants.NormalStepLowOffset;
        var high = _specification[Hd63463Constants.SpecifySectorSize] >> Hd63463Constants.StepHighShift;
        var highCycles = ParallelSeek && low == byte.MaxValue ? Hd63463Constants.FastestStepHighCycles
            : high == 0 ? Hd63463Constants.DefaultStepHighCycles : high * Hd63463Constants.StepHighMultiplier + Hd63463Constants.StepHighOffset;
        return Hd63463Constants.DirectionSetupCycles + steps * (lowCycles + highCycles);
    }
}
