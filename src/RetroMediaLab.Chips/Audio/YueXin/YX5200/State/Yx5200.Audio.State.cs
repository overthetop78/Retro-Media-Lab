using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly BandLimitedBuffer _output;
    private readonly short[] _audioBuffer = new short[Yx5200AudioConstants.AudioBufferLength];
    private short _previousLeft;
    private short _previousRight;
    private bool _dacEnabled;
    private Yx5200EqualizerPreset _equalizerPreset;
    private bool _equalizerAudioApplied;
    private byte _playbackVolume;
    private bool _amplifierEnabled;
    private byte _amplifierGain;
}
