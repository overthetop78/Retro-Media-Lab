using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly int[] _cylinders = new int[Hd63463Constants.UnitCount];

    private readonly int[] _heads = new int[Hd63463Constants.UnitCount];

    private readonly int[] _sectors = new int[Hd63463Constants.UnitCount];

    private readonly int[] _recordLengths = new int[Hd63463Constants.UnitCount];

    private readonly bool[] _specified = new bool[Hd63463Constants.UnitCount];

    private readonly int[] _latencies = Enumerable.Repeat(Hd63463Constants.DefaultLatencyMilliseconds, Hd63463Constants.UnitCount).ToArray();

    private readonly int[] _writeLatencies = Enumerable.Repeat(Hd63463Constants.DefaultLatencyMilliseconds, Hd63463Constants.UnitCount).ToArray();

    private readonly int[] _speeds = Enumerable.Repeat(Hd63463Constants.DefaultSpeedPercent, Hd63463Constants.UnitCount).ToArray();

    private readonly int[] _rotationsPerMinute = Enumerable.Repeat(Hd63463Constants.DefaultRotationsPerMinute, Hd63463Constants.UnitCount).ToArray();

    public void Configure(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null, int rotationsPerMinute = Hd63463Constants.DefaultRotationsPerMinute)
    {
        CheckedUnit(unit);
        ArgumentOutOfRangeException.ThrowIfNegative(latencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(latencyMilliseconds, Hd63463Constants.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(speedPercent);
        var writeLatency = writeLatencyMilliseconds ?? latencyMilliseconds;
        ArgumentOutOfRangeException.ThrowIfNegative(writeLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(writeLatency, Hd63463Constants.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rotationsPerMinute);
        _latencies[unit] = latencyMilliseconds;
        _writeLatencies[unit] = writeLatency;
        _speeds[unit] = speedPercent;
        _rotationsPerMinute[unit] = rotationsPerMinute;
        _rotationRates[unit] = (long)rotationsPerMinute * speedPercent;
    }
}
