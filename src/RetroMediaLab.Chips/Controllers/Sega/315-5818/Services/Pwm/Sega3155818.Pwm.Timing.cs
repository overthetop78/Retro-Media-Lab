namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    private int Period => Math.Max(1, (_cycle - 1) & PwmSampleMask);
    /// <summary>Next PWM edge in thirds of a master clock, relative to the frame; MaxValue when stopped.</summary>
    public long NextEventTime
    {
        get
        {
            if (_cycle == 1 || (_control & PwmOutputModeMask) == 0) return long.MaxValue;
            return _nextTick;
        }
    }

    public void Update(uint tick) => UpdateAtMasterClockThirds((long)tick * PwmTimeUnitsPerMasterClock);

    /// <summary>Advance from SH-2 clocks without rounding the 3/7 clock ratio.</summary>
    public void UpdateAtMasterClockThirds(long time)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(time);
        if (time > PwmMaximumTime) throw new ArgumentOutOfRangeException(nameof(time));
        if (_updating || time < _lastTime) return;
        _updating = true;
        uint revision = _stateRevision;
        try
        {
            _lastTime = time;
            if (_cycle == 1 || (_control & PwmOutputModeMask) == 0)
            {
                _nextTick = time + Period * PwmPeriodTimeUnits;
                return;
            }
            while (_nextTick <= time)
            {
                if (_cycle == 1 || (_control & PwmOutputModeMask) == 0) break;
                int period = Period;
                uint eventTick = (uint)(_nextTick / PwmTimeUnitsPerMasterClock);
                for (int c = 0; c < PwmChannelCount; c++)
                {
                    if (_count[c] == 0) continue;
                    _sample[c] = _fifo[c * PwmFifoDepth + _head[c]];
                    _head[c] = (_head[c] + 1) % PwmFifoDepth;
                    _count[c]--;
                }
                int leftMode = _control & PwmChannelModeMask, rightMode = (_control >> PwmRightChannelModeShift) & PwmChannelModeMask;
                int left = leftMode == 1 ? ConvertSample(_sample[0], period) : leftMode == 2 ? ConvertSample(_sample[1], period) : 0;
                int right = rightMode == 1 ? ConvertSample(_sample[1], period) : rightMode == 2 ? ConvertSample(_sample[0], period) : 0;
                PublishOutput(eventTick, left, right);
                // Complete this edge before a callback can write PWM registers through DMA.
                _nextTick += (long)period * PwmPeriodTimeUnits;
                int timer = (_control >> PwmTimerShift) & PwmTimerValueMask;
                if (++_periods >= (timer == 0 ? PwmTimerMaximumInterval : timer))
                {
                    _periods = 0;
                    InterruptPending = true;
                    if ((_control & PwmDmaEnableMask) != 0)
                    {
                        _dmaRequest = true;
                        DmaRequested?.Invoke();
                        if (revision != _stateRevision) return;
                    }
                    InterruptChanged?.Invoke();
                    if (revision != _stateRevision) return;
                }
            }
        }
        finally { _updating = false; }
    }

    public void EndFrame(uint clocks)
    {
        uint revision = _stateRevision;
        Update(clocks);
        if (revision != _stateRevision) return;
        _nextTick -= (long)clocks * PwmTimeUnitsPerMasterClock;
        _lastTime = 0;
    }
}
