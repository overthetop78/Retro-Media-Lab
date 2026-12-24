using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private IYx5200AudioPlayback? _track;
    private ushort _trackIndex;
    private Yx5200PlaybackState _playbackState;
    private byte _playbackLoop;
    private Yx5200PlaybackMode _mode;
    private int _randomSeed = 1;
}
