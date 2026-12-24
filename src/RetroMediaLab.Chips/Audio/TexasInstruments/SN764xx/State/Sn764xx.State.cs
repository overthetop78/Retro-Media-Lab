using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Enums;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    private readonly int _clockRatio;
    private readonly uint _maximumFrameTimestamp;
    private readonly BandLimitedBuffer _output;

    private readonly Sn764xxProfile _type;
    private readonly int[] _registers = new int[RegisterCount];
    private readonly int[] _frequencyIncrement = new int[ChannelCount];
    private readonly int[] _frequencyCounter = new int[ChannelCount];
    private readonly int[] _polarity = new int[ChannelCount];
    private readonly int[] _channelDelta = new int[StereoValueCount];
    private readonly int[] _channelOutput = new int[StereoValueCount];
    private readonly int[] _channelAmplification = new int[StereoValueCount];
    private int _clocks;
    private int _latch;
    private readonly int _zeroFrequencyIncrement;
    private int _noiseShiftValue;
    private readonly int _noiseShiftWidth;
    private readonly int _noiseTapDistance;

    private readonly int[] _channelVolumes = [FullAmplification, FullAmplification, FullAmplification, FullAmplification];
}
