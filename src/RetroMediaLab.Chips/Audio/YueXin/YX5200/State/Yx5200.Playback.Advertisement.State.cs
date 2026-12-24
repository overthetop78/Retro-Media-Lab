using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private IYx5200AudioPlayback? _backgroundTrack;
    private Yx5200MediaAddress _backgroundAddress;
    private Yx5200PlaybackMode _backgroundMode;
    private byte _backgroundLoop;
}
