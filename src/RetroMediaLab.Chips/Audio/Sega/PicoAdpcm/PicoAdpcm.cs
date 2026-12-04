using RetroMediaLab.Chips.Audio.Common.Resampling;
namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

/// <summary>Pico slave ADPCM ASIC with its FIFO and programmable output filter.</summary>
/// <remarks>Decoder and filter adapted from PicoDrive pico/pico/xpcm.c (notaz, irixxxx),
/// derived from the MAME uPD7759 driver. The caller owns the output buffer and clock.</remarks>
public sealed partial class PicoAdpcm
{
    public const int AdpcmClock = 320000;
    private const int Start = 1, Header = 2, CountHeader = 3;
    private readonly BandLimitedBuffer _output;
    private readonly Action<bool> _interrupt;
    private readonly byte[] _fifo = new byte[64];
    private readonly int[] _x = new int[3], _y = new int[3];
    private int _head, _count, _phase = Start, _samplePosition, _sample, _decoderState;
    private int _nibbles, _silence, _rate, _high = 1, _cache, _control;
    private int _lastOutput, _filterIndex, _gain = 32, _sampleRate = 44100, _stepSamples;
    private int _filterA0, _filterA1, _filterGain;
    private uint _masterClock;
    private long _nextSampleTick;
    private bool _irq;

    public PicoAdpcm(BandLimitedBuffer output, Action<bool> interrupt)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _interrupt = interrupt ?? throw new ArgumentNullException(nameof(interrupt));
    }

    public void Configure(uint masterClock, int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfZero(masterClock);
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sampleRate, 384000);
        if (_sampleRate != sampleRate)
        {
            _nextSampleTick = _nextSampleTick * sampleRate / _sampleRate;
            Array.Clear(_x);
            Array.Clear(_y);
        }
        _masterClock = masterClock;
        _sampleRate = sampleRate;
        _stepSamples = (int)(((long)sampleRate << 16) / AdpcmClock);
        ConfigureFilter();
    }

    public void Reset()
    {
        Array.Clear(_fifo);
        Array.Clear(_x);
        Array.Clear(_y);
        _head = _count = _samplePosition = _sample = _decoderState = 0;
        _nibbles = _silence = _rate = _cache = _control = _lastOutput = _filterIndex = 0;
        _phase = Start;
        _high = 1;
        _gain = 32;
        _nextSampleTick = 0;
        SetInterrupt(false);
        ConfigureFilter();
    }
}
