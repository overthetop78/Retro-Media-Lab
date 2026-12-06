using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private Yx5200MediaDevice _selectedDevice = Yx5200MediaDevice.Sd;
    private Yx5200MediaAddress _trackAddress;

    public Yx5200MediaDevice SelectedDevice => _selectedDevice;

    private bool SelectDevice(ushort parameter)
    {
        if (parameter == (ushort)Yx5200MediaDevice.Sleep)
        {
            _playbackState = Yx5200PlaybackState.Sleeping;
            return true;
        }
        var device = (Yx5200MediaDevice)parameter;
        if (!_media.AvailableDevices.Contains(device))
        {
            QueueResponse(0x40, 6);
            return false;
        }
        UnloadAllTracks();
        _selectedDevice = device;
        return true;
    }

    private bool LoadAddress(Yx5200MediaAddress address, byte repeat)
    {
        ClearBackground();
        _trackAddress = address;
        LoadTrack(address.Index, repeat);
        if (_track is not null)
            return true;
        QueueResponse(0x40, 6);
        return false;
    }

    private bool ProcessMediaQuery(byte command)
    {
        if (command == 0x46)
        {
            if (_media.FirmwareVersion is ushort version) QueueResponse(command, version);
            return true;
        }
        if (command == 0x45)
            return true; // Reserved by the documented firmware; no fabricated mode code.
        Yx5200MediaDevice device = command switch
        {
            0x47 or 0x4b => Yx5200MediaDevice.Usb,
            0x48 or 0x4c => Yx5200MediaDevice.Sd,
            0x49 or 0x4d => Yx5200MediaDevice.Flash,
            _ => 0
        };
        if (device == 0)
            return false;
        if (command <= 0x49)
        {
            int count = _media.GetTracks(device, Yx5200MediaKind.Index, 0).Count;
            if (count <= ushort.MaxValue) QueueResponse(command, (ushort)count);
        }
        else QueueResponse(command, _trackAddress.Device == device ? _trackIndex : (ushort)0);
        return true;
    }
}
