namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    private void PublishOutput(uint tick, int left, int right)
    {
        _output.AddDeltaFast(tick, left - _lastLeft, right - _lastRight);
        _lastLeft = left;
        _lastRight = right;
    }

    private static int ConvertSample(int sample, int period) =>
        Math.Clamp((sample * 2 - period) * PwmOutputScale / period, short.MinValue, short.MaxValue);
}
