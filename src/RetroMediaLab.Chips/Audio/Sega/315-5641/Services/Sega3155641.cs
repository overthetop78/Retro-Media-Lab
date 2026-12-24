using RetroMediaLab.Chips.Audio.Common.Resampling;
namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

/// <summary>Sega 315-5641 PCM model with a FIFO interface and programmable output filter.</summary>
/// <remarks>Decoder and filter adapted from PicoDrive pico/pico/xpcm.c (notaz, irixxxx),
/// derived from the MAME uPD7759 driver. The caller owns the output buffer and clock.</remarks>
public sealed partial class Sega3155641
{
    private readonly BandLimitedBuffer _output;
    private readonly Action<bool> _interrupt;

    public Sega3155641(BandLimitedBuffer output, Action<bool> interrupt)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _interrupt = interrupt ?? throw new ArgumentNullException(nameof(interrupt));
    }

    public void Configure(uint masterClock, int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfZero(masterClock);
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sampleRate, MaximumSampleRate);
        if (_sampleRate != sampleRate)
        {
            long whole = _nextSampleTick / _sampleRate;
            long remainder = _nextSampleTick % _sampleRate;
            _nextSampleTick = whole * sampleRate + remainder * sampleRate / _sampleRate;
            Array.Clear(_x);
            Array.Clear(_y);
        }
        _masterClock = masterClock;
        _sampleRate = sampleRate;
        _stepSamples = (int)(((long)sampleRate << SampleFractionBits) / AdpcmClock);
        ConfigureFilter();
    }

    public void Reset()
    {
        Array.Clear(_fifo);
        Array.Clear(_x);
        Array.Clear(_y);
        _head = _count = _samplePosition = _sample = _decoderState = 0;
        _nibbles = _silence = _rate = _cache = _control = _lastOutput = 0;
        _phase = DecoderPhase.Start;
        _filterMode = FilterMode.None;
        _high = 1;
        _gain = DefaultGain;
        _nextSampleTick = 0;
        SetInterrupt(false);
        ConfigureFilter();
    }
}
