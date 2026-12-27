using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _delay;

    private void BeginDelay()
    {
        _status |= Hd63463Constants.Busy;
        _activity = Math.Max(1, _clock / Hd63463Constants.MillisecondsPerSecond * Hd63463Constants.ActivityMilliseconds);
        var latency = Writing ? _writeLatencies[_unit] : _latencies[_unit];
        _delay = Delay(Hd63463Constants.CommandMicroseconds + latency * Hd63463Constants.MillisecondsPerSecond);
        UpdateInterrupt();
    }

    private int Delay(int microseconds)
    {
        var speed = _speeds[_unit];
        // Cancel the fixed percent factor before multiplication to keep the
        // intermediate product within long for all accepted int inputs.
        return speed == 0 ? 1 : (int)Math.Clamp((long)_clock * microseconds
            / (Hd63463Constants.MicrosecondsPerSecond / Hd63463Constants.DefaultSpeedPercent)
            / speed, 1, int.MaxValue);
    }

    private int ControllerCycles(int cycles) =>
        (int)Math.Clamp(((long)cycles * _clock + Hd63463Constants.ControllerClockHz - 1) / Hd63463Constants.ControllerClockHz, 1, int.MaxValue);
}
