using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private bool PlayFolder(ushort folder, ushort index, ushort maximumFolder, ushort maximumTrack)
    {
        if (folder == 0 || folder > maximumFolder || index == 0 || index > maximumTrack)
        {
            QueueResponse(0x40, 5);
            return false;
        }
        _mode = Yx5200PlaybackMode.Single;
        return LoadAddress(new(_selectedDevice, Yx5200MediaKind.Folder, folder, index), 0);
    }
}
