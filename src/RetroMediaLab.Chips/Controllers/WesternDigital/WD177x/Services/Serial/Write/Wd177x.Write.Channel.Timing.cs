using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xWriteChannel
{
    internal void Tick()
    {
        if (!_gate)
        {
            _halfClocks += C.HalfClocksPerClock;
            return;
        }

        var target = _halfClocks + C.HalfClocksPerClock;

        if (target >= _halfClocks
            && (_risingEdge == 0 || _risingEdge > target)
            && (_fallingEdge == 0 || _fallingEdge > target)
            && (_remainingCells == 0
                || (_nextCell > target
                    && _nextCell - target
                        > C.PrecompensationHalfClocks)))
        {
            _halfClocks = target;
            return;
        }

        TickActive();
    }

    private void TickActive()
    {
        for (var half = 0;
             half < C.HalfClocksPerClock;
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
                _nextCell - C.PrecompensationHalfClocks)
            {
                PreparePulse();
            }

            if (_halfClocks != _nextCell)
                continue;

            _remainingCells--;

            var bit = (_word >> _remainingCells
                & C.LowBit) != 0;

            if ((_remainingCells & C.LowBit) == 0)
            {
                _crc = Wd177xCrc.AddBit(_crc, bit);

                _dataHistory = (
                    (_dataHistory << 1)
                    | (bit ? 1 : 0))
                    & C.PreviousDataMask;
            }

            _nextCell += (ulong)CellHalfClocks;
        }
    }

    internal void AdvanceIdle(int clocks) => _halfClocks += (ulong)clocks * C.HalfClocksPerClock;
    private void PreparePulse()
    {
        var position = _remainingCells - 1;
        if ((_word >> position & C.LowBit) == 0) return;
        var offset = 0;
        if (DoubleDensity && PrecompensationEnabled)
        {
            var dataPosition = position & ~C.LowBit;
            var current = (int)(_word >> dataPosition & C.LowBit);
            var next = dataPosition >= C.CellsPerDataBit
                ? (int)(_word >> (dataPosition - C.CellsPerDataBit) & C.LowBit)
                : _nextDataBit ? 1 : 0;
            var pattern = _dataHistory << C.CellsPerDataBit | current << 1 | next;
            if ((pattern & C.PrecompensationShortMask) == C.EarlyDataPattern || pattern == C.EarlyClockPattern)
                offset = -C.PrecompensationHalfClocks;
            else if ((pattern & C.PrecompensationShortMask) == C.LateDataPattern || pattern == C.LateClockPattern)
                offset = C.PrecompensationHalfClocks;
        }
        _risingEdge = (ulong)((long)_nextCell + offset);
        _fallingEdge = _nextCell + (ulong)(DoubleDensity ? C.MfmPulseHalfClocks : C.FmPulseHalfClocks);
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
