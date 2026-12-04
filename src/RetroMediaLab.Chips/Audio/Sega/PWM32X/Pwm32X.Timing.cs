namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    private int Period => Math.Max(1, (_cycle - 1) & 4095);
    /// <summary>Next PWM edge in thirds of a master clock, relative to the frame; MaxValue when stopped.</summary>
    public long NextEventTime
    {
        get
        {
            if (_cycle == 1 || (_control & 15) == 0) return long.MaxValue;
            return _nextTick;
        }
    }

    public void Update(uint tick) => UpdateAtMasterClockThirds((long)tick * 3);

    /// <summary>Advance from SH-2 clocks without rounding the 3/7 clock ratio.</summary>
    public void UpdateAtMasterClockThirds(long time)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(time);
        if (time > uint.MaxValue * 3L + 2) throw new ArgumentOutOfRangeException(nameof(time));
        uint tick = (uint)(time / 3);
        if (_updating || time < _lastTime) return;
        _updating = true;
        try
        {
            _tick = tick;
            _lastTime = time;
            if (_cycle == 1 || (_control & 15) == 0)
            {
                _nextTick = time + Period * 7;
                return;
            }
            while (_nextTick <= time)
            {
                if (_cycle == 1 || (_control & 15) == 0) break;
                int period = Period;
                uint eventTick = (uint)(_nextTick / 3);
                for (int c = 0; c < 2; c++)
                {
                    if (_count[c] == 0) continue;
                    _sample[c] = _fifo[c * 3 + _head[c]];
                    _head[c] = (_head[c] + 1) % 3;
                    _count[c]--;
                }
                int leftMode = _control & 3, rightMode = (_control >> 2) & 3;
                int left = leftMode == 1 ? ConvertSample(_sample[0], period) : leftMode == 2 ? ConvertSample(_sample[1], period) : 0;
                int right = rightMode == 1 ? ConvertSample(_sample[1], period) : rightMode == 2 ? ConvertSample(_sample[0], period) : 0;
                PublishOutput(eventTick, left, right);
                // Complete this edge before a callback can write PWM registers through DMA.
                _nextTick += period * 7L;
                int timer = (_control >> 8) & 15;
                if (++_periods >= (timer == 0 ? 16 : timer))
                {
                    _periods = 0;
                    InterruptPending = true;
                    if ((_control & 0x80) != 0) _dmaRequest = true;
                    InterruptChanged?.Invoke();
                }
            }
        }
        finally { _updating = false; }
    }

    public void EndFrame(uint clocks)
    {
        Update(clocks);
        _nextTick -= clocks * 3L;
        _tick = 0;
        _lastTime = 0;
    }
}
