using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.Sega.PSG.Contracts;

namespace RetroMediaLab.Chips.Audio.Sega.PSG.Services;

public sealed partial class SegaPsg
{
    private readonly int _clockRatio;
    public const int ContextSize = 42 * sizeof(int);
    private SegaPsgType _type;
    private readonly BandLimitedBuffer _output;
    private readonly int[] _registers = new int[8];
    private readonly int[] _frequencyIncrement = new int[4];
    private readonly int[] _frequencyCounter = new int[4];
    private readonly int[] _polarity = new int[4];
    private readonly int[] _channelDelta = new int[8];
    private readonly int[] _channelOutput = new int[8];
    private readonly int[] _channelAmplification = new int[8];
    private int _clocks;
    private int _latch;
    private int _zeroFrequencyIncrement;
    private int _noiseShiftValue;
    private int _noiseShiftWidth;
    private int _noiseBitMask;

    public bool HighQuality { get; set; }
    private readonly int[] _channelVolumes = [100, 100, 100, 100];
    /// <summary>Host mixing levels in percent; these do not alter emulated registers.</summary>
    public Span<int> ChannelVolumes => _channelVolumes;

    public SegaPsg(BandLimitedBuffer output, SegaPsgType type, int clockMultiplier = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(clockMultiplier, 1);
        _clockRatio = checked(16 * clockMultiplier);
        _output = output;
        Initialize(type);
    }

    public void Initialize(SegaPsgType type)
    {
        _type = type;
        Array.Fill(_channelAmplification, 100);
        _zeroFrequencyIncrement = (type == SegaPsgType.Discrete ? 0x400 : 1) * _clockRatio;
        _noiseShiftWidth = type == SegaPsgType.Discrete ? 14 : 15;
        _noiseBitMask = type == SegaPsgType.Discrete ? 3 : 9;
    }

    public void Reset()
    {
        Array.Clear(_registers);
        // Deterministic silent initialization, not a guaranteed discrete TI power-on state.
        for (int i = 0; i < 4; i++) _registers[i * 2 + 1] = 15;
        Array.Clear(_frequencyCounter);
        Array.Clear(_channelDelta);
        Array.Clear(_channelOutput);
        for (int i = 0; i < 4; i++)
        {
            _frequencyIncrement[i] = i < 3 ? _zeroFrequencyIncrement : 16 * _clockRatio;
            _polarity[i] = -1;
        }
        _latch = 3;
        _noiseShiftValue = 1 << _noiseShiftWidth;
        _clocks = 0;
    }

}
