using Vdu80CharacterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Constants.Vdu80CharacterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;

public sealed partial class Vdu80CharacterGenerator
{
    /// <summary>Complete character periods with unchanged data and video.
    /// Caller bounds the interval before any external character/raster/DE/CU
    /// input change. The six dot periods and intervening20 ns NL pulses remain
    /// represented by their effects on the physical components' clock totals.</summary>
    public bool TryAdvanceSettledCharacterPeriods(int periods, out bool white)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(periods);
        white = false;
        var data = (byte)(_characterData | (_delayedDisplay ? 0x80 : 0));
        if (periods == 0 || _characterClockHigh || _latch.ClockHigh || _loadDeadline.HasValue
            || !_stableClockCandidate || !_serialKnown || _serialHigh
            || _latchedData != data || _latch.DataInput != data) return false;
        var target = checked(_timeNanoseconds + periods * Vdu80CharacterConstants.CharacterPeriodNanoseconds);
        if (target >= _nextDeadline) return false;
        // Prevalidate the other package before the serializer updates its own
        // counts. The established latch value cannot publish a new output.
        _ = checked(_latch.InputClockCount + periods);
        if (!_serializer.TryAdvanceConstantLoadedPeriods(periods * Vdu80CharacterConstants.DotPeriodsPerCharacter, periods)) return false;
        _latch.AdvanceClocks(periods);
        _timeNanoseconds = target;
        // A character contains12 rational half-dots, exactly500 ns. Fraction,
        // CLK levels, NL high, ROM and output caches retain their final values.
        white = _videoWhite == true;
        return true;
    }
}
