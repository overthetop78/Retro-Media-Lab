namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    private void PublishOutput(uint tick, int left, int right)
    {
        _output.AddDeltaFast(tick, left - _lastLeft, right - _lastRight);
        _lastLeft = left;
        _lastRight = right;
    }

    private static int ConvertSample(int sample, int period) =>
        Math.Clamp((sample * 2 - period) * 16384 / period, -32768, 32767);
}
