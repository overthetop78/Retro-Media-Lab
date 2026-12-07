using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly int[] _cylinders = new int[C.UnitCount];

    private readonly int[] _heads = new int[C.UnitCount];

    private readonly int[] _sectors = new int[C.UnitCount];

    private readonly int[] _recordLengths = new int[C.UnitCount];

    private readonly bool[] _specified = new bool[C.UnitCount];

    private readonly int[] _latencies = Enumerable.Repeat(C.DefaultLatencyMilliseconds, C.UnitCount).ToArray();

    private readonly int[] _writeLatencies = Enumerable.Repeat(C.DefaultLatencyMilliseconds, C.UnitCount).ToArray();

    private readonly int[] _speeds = Enumerable.Repeat(C.DefaultSpeedPercent, C.UnitCount).ToArray();

    private readonly int[] _rotationsPerMinute = Enumerable.Repeat(C.DefaultRotationsPerMinute, C.UnitCount).ToArray();

    public void Configure(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null, int rotationsPerMinute = C.DefaultRotationsPerMinute)
    {
        CheckedUnit(unit);
        ArgumentOutOfRangeException.ThrowIfNegative(latencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(latencyMilliseconds, C.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(speedPercent);
        var writeLatency = writeLatencyMilliseconds ?? latencyMilliseconds;
        ArgumentOutOfRangeException.ThrowIfNegative(writeLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(writeLatency, C.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rotationsPerMinute);
        _latencies[unit] = latencyMilliseconds;
        _writeLatencies[unit] = writeLatency;
        _speeds[unit] = speedPercent;
        _rotationsPerMinute[unit] = rotationsPerMinute;
        _rotationRates[unit] = (long)rotationsPerMinute * speedPercent;
    }
}
