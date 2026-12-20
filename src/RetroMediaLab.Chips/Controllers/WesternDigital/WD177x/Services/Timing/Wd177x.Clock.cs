using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public int ClockFrequency => _clock;
    public int HalfClocksPerClock => Wd177xConstants.HalfClocksPerClock;

    public ulong HalfClocks => _writer.HalfClocks;

    public ulong ClockCount =>
        _writer.HalfClocks / Wd177xConstants.HalfClocksPerClock;

    private int ByteClocks => CellClocks * Wd177xConstants.CellsPerWord;

    private int CellClocks =>
        DoubleDensity
            ? Wd177xConstants.MfmCellClocks
            : Wd177xConstants.FmCellClocks;

    private static bool IsReadPhase(Phase phase)
    {
        return phase is Phase.SearchId
            or Phase.ReadId
            or Phase.SearchData
            or Phase.ReadData
            or Phase.ReadDataCrc
            or Phase.ReadTrack;
    }

    public void Tick()
    {
        _writer.Tick();

        if (_reset)
            return;

        if (_phase == Phase.WriteTrack
            && _formatCrc
            && !_formatCrcRequested
            && _writer.RemainingCells <= Wd177xConstants.CellsPerWord)
        {
            _formatCrcRequested = true;
            RequestWriteData();
        }

        if (_timer > 0 && --_timer == 0)
            TimerFinished();

        if (IsReadPhase(_phase))
            _reader.Tick(_readData);

        if (_timer == 0
            && (_phase is Phase.WriteLead
                or Phase.WriteMark
                or Phase.WriteData
                or Phase.WriteCrc
                or Phase.WriteTail
                or Phase.WriteFinish
                or Phase.WriteTrack)
            && _writer.CanLoad)
        {
            QueueWriteWord();
        }
    }

    public void Advance(int clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);

        while (clocks > 0)
        {
            if (_phase == Phase.Idle)
            {
                _writer.AdvanceIdle(clocks);
                return;
            }

            if (clocks > 1 && !_writer.Gate)
            {
                var consumed = AdvanceWithStableInputs(clocks);

                if (consumed > 0)
                {
                    clocks -= consumed;
                    continue;
                }
            }

            Tick();
            clocks--;
        }
    }

    private int Milliseconds(int value)
    {
        return checked((int)(
            (long)Wd177xConstants.SiliconClock * value
            / Wd177xConstants.MillisecondsPerSecond));
    }

    /// <summary>
    /// Avance les cycles strictement antérieurs au prochain
    /// événement interne lorsque les entrées restent stables.
    /// </summary>
    public int AdvanceWithStableInputs(int clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);

        if (clocks == 0 || _writer.Gate)
            return 0;

        if (!_reset
            && _phase >= Phase.WriteGap
            && _phase is not (
                Phase.WriteGap
                or Phase.WriteTrackPrime
                or Phase.WaitWriteTrack))
        {
            return 0;
        }

        var reading = !_reset && IsReadPhase(_phase);

        var quiet = clocks;

        if (!_reset && _timer > 0 && quiet >= _timer)
            quiet = _timer - 1;

        if (reading)
        {
            var sample = _reader.ClocksUntilWork(_readData);

            if (quiet >= sample)
                quiet = sample - 1;
        }

        if (quiet <= 0)
            return 0;

        _writer.AdvanceIdle(quiet);

        if (!_reset)
        {
            if (_timer > 0)
                _timer -= quiet;

            if (reading)
                _reader.AdvanceQuiet(_readData, quiet);
        }

        return quiet;
    }

    public void AdvanceTo(ulong clockCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(
            clockCount, ClockCount);

        var remaining = clockCount - ClockCount;

        while (remaining != 0)
        {
            var clocks = (int)Math.Min(
                remaining,
                (ulong)int.MaxValue);

            Advance(clocks);

            remaining -= (ulong)clocks;
        }
    }
}
