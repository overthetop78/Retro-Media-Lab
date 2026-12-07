using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _delay;

    private void BeginDelay()
    {
        _status |= C.Busy;
        _activity = Math.Max(1, _clock / C.MillisecondsPerSecond * C.ActivityMilliseconds);
        var latency = Writing ? _writeLatencies[_unit] : _latencies[_unit];
        _delay = Delay(C.CommandMicroseconds + latency * C.MillisecondsPerSecond);
        UpdateInterrupt();
    }

    private int Delay(int microseconds)
    {
        var speed = _speeds[_unit];
        return speed == 0 ? 1 : (int)Math.Clamp((long)_clock * microseconds * C.DefaultSpeedPercent
            / C.MicrosecondsPerSecond / speed, 1, int.MaxValue);
    }

    private int ControllerCycles(int cycles) =>
        (int)Math.Clamp(((long)cycles * _clock + C.ControllerClockHz - 1) / C.ControllerClockHz, 1, int.MaxValue);
}
