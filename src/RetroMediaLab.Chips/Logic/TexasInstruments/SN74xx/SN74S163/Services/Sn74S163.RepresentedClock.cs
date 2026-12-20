using Sn74S163Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Constants.Sn74S163Constants;

namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

public sealed partial class Sn74S163
{
    /// <summary>Resolve a long represented range. Only the count and elapsed
    /// source periods need materializing before the final ordinary capture,
    /// which establishes every final input and output pin.</summary>
    internal byte ResolveRepresentedClockRange(long periods, Sn74S163PeriodicInputs inputs, long originClock)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periods);
        var end = checked(_inputClockCount + periods);
        var beforeLast = inputs.CountAfter(_count, _inputClockCount, originClock, periods - 1);
        _count = beforeLast;
        _inputClockCount = end - 1;
        return ResolveRepresentedClockPeriods(1, inputs, originClock);
    }

    /// <summary>Resolve an interval whose intervening pin changes and internal
    /// recipients are already represented by the supplied periodic input graph.
    /// No pin callback is replayed. The owner publishes external observations
    /// only after all receivers of the shared edge have reached this position.</summary>
    internal byte ResolveRepresentedClockPeriods(int periods, Sn74S163PeriodicInputs inputs, long originClock)
    {
        var capture = inputs.Capture(_count, _inputClockCount, originClock, periods);
        var total = checked(_inputClockCount + periods);
        _count = (byte)((capture >> Sn74S163Constants.PeriodicCountShift) & Sn74S163Constants.CounterMask);
        _clearHigh = (capture & (Sn74S163Constants.ClearHigh << Sn74S163Constants.PeriodicInputShift)) != 0;
        _loadHigh = (capture & (Sn74S163Constants.LoadHigh << Sn74S163Constants.PeriodicInputShift)) != 0;
        _enableP = (capture & (Sn74S163Constants.EnableP << Sn74S163Constants.PeriodicInputShift)) != 0;
        _enableTMask = (capture & (Sn74S163Constants.EnableT << Sn74S163Constants.PeriodicInputShift)) != 0 ? Sn74S163Constants.CarryMask : (byte)0;
        _data = (byte)(capture >> (Sn74S163Constants.PeriodicInputShift + Sn74S163Constants.DataShift));
        _inputClockCount = total;
        _clockPending = false;
        _clockHigh = true;
        _publishedOutputs = (byte)(_count | ((_count + 1) & _enableTMask));
        return _publishedOutputs;
    }
}
