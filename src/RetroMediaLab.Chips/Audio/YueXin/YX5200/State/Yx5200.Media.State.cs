using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly IYx5200MediaProvider _media;
    private Yx5200MediaDevice _selectedDevice = Yx5200MediaDevice.Sd;
    private Yx5200MediaAddress _trackAddress;
}
