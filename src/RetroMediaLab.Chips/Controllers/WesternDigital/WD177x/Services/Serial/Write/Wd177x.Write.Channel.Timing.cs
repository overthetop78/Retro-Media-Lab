using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xWriteChannel
{
    internal void Tick()
    {
        if (!_gate)
        {
            _halfClocks += Wd177xConstants.HalfClocksPerClock;
            return;
        }

        var target = _halfClocks + Wd177xConstants.HalfClocksPerClock;

        if (target >= _halfClocks
            && (_risingEdge == 0 || _risingEdge > target)
            && (_fallingEdge == 0 || _fallingEdge > target)
            && (_remainingCells == 0
                || (_nextCell > target
                    && _nextCell - target
                        > Wd177xConstants.PrecompensationHalfClocks)))
        {
            _halfClocks = target;
            return;
        }

        TickActive();
    }

    private void TickActive()
    {
        for (var half = 0;
             half < Wd177xConstants.HalfClocksPerClock;
             half++)
        {
            _halfClocks++;

            if (_risingEdge != 0
                && _halfClocks == _risingEdge)
            {
                _risingEdge = 0;
                SetWriteData(true);
            }

            if (_fallingEdge != 0
                && _halfClocks == _fallingEdge)
            {
                _fallingEdge = 0;
                SetWriteData(false);
            }

            if (!_gate || _remainingCells == 0)
                continue;

            if (_halfClocks ==
                _nextCell - Wd177xConstants.PrecompensationHalfClocks)
            {
                PreparePulse();
            }

            if (_halfClocks != _nextCell)
                continue;

            _remainingCells--;

            var bit = (_word >> _remainingCells
                & Wd177xConstants.LowBit) != 0;

            if ((_remainingCells & Wd177xConstants.LowBit) == 0)
            {
                _crc = Wd177xCrc.AddBit(_crc, bit);

                _dataHistory = (
                    (_dataHistory << 1)
                    | (bit ? 1 : 0))
                    & Wd177xConstants.PreviousDataMask;
            }

            _nextCell += (ulong)CellHalfClocks;
        }
    }

    internal void AdvanceIdle(int clocks) => _halfClocks += (ulong)clocks * Wd177xConstants.HalfClocksPerClock;
    private void PreparePulse()
    {
        var position = _remainingCells - 1;
        if ((_word >> position & Wd177xConstants.LowBit) == 0) return;
        var offset = 0;
        if (DoubleDensity && PrecompensationEnabled)
        {
            var dataPosition = position & ~Wd177xConstants.LowBit;
            var current = (int)(_word >> dataPosition & Wd177xConstants.LowBit);
            var next = dataPosition >= Wd177xConstants.CellsPerDataBit
                ? (int)(_word >> (dataPosition - Wd177xConstants.CellsPerDataBit) & Wd177xConstants.LowBit)
                : _nextDataBit ? 1 : 0;
            var pattern = _dataHistory << Wd177xConstants.CellsPerDataBit | current << 1 | next;
            if ((pattern & Wd177xConstants.PrecompensationShortMask) == Wd177xConstants.EarlyDataPattern || pattern == Wd177xConstants.EarlyClockPattern)
                offset = -Wd177xConstants.PrecompensationHalfClocks;
            else if ((pattern & Wd177xConstants.PrecompensationShortMask) == Wd177xConstants.LateDataPattern || pattern == Wd177xConstants.LateClockPattern)
                offset = Wd177xConstants.PrecompensationHalfClocks;
        }
        _risingEdge = (ulong)((long)_nextCell + offset);
        _fallingEdge = _nextCell + (ulong)(DoubleDensity ? Wd177xConstants.MfmPulseHalfClocks : Wd177xConstants.FmPulseHalfClocks);
        if (_risingEdge == _halfClocks)
        {
            _risingEdge = 0;
            SetWriteData(true);
        }
    }

    private void SetWriteData(bool active)
    {
        if (WriteData == active) return;
        WriteData = active;
        WriteDataChanged?.Invoke(_halfClocks, active);
    }
}
