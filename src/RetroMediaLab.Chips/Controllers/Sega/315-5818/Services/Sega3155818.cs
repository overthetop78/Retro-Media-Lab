using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

/// <summary>Implemented PWM block of the Sega 315-5818 MARS interface ASIC. Timestamps are Mega Drive master clocks; the output buffer is borrowed.</summary>
public sealed partial class Sega3155818
{
    private readonly BandLimitedBuffer _output;
    public Sega3155818(BandLimitedBuffer output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        Reset();
    }

    public void Reset()
    {
        unchecked { _stateRevision++; }
        // Remove only this block's contribution; the machine owns the shared buffer.
        PublishOutput((uint)(_lastTime / PwmTimeUnitsPerMasterClock), 0, 0);
        Array.Clear(_fifo);
        Array.Clear(_head);
        Array.Clear(_count);
        Array.Clear(_sample);
        Array.Clear(_writeLatch);
        _lastTime = 0;
        _control = _cycle = 0;
        _nextTick = PwmSampleMask * PwmPeriodTimeUnits;
        _periods = _lastLeft = _lastRight = 0;
        _dmaRequest = false;
        InterruptPending = false;
        InterruptChanged?.Invoke();
    }
}
