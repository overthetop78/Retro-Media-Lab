using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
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
            QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.MediaUnavailable);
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
        QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.MediaUnavailable);
        return false;
    }

    private bool ProcessMediaQuery(byte command)
    {
        if (command == (byte)Yx5200Query.FirmwareVersion)
        {
            if (_media.FirmwareVersion is ushort version) QueueResponse(command, version);
            return true;
        }
        if (command == (byte)Yx5200Query.ReservedMode)
            return true; // Reserved by the documented firmware; no fabricated mode code.
        Yx5200MediaDevice device = command switch
        {
            (byte)Yx5200Query.UsbTrackCount or (byte)Yx5200Query.UsbCurrentTrack => Yx5200MediaDevice.Usb,
            (byte)Yx5200Query.SdTrackCount or (byte)Yx5200Query.SdCurrentTrack => Yx5200MediaDevice.Sd,
            (byte)Yx5200Query.FlashTrackCount or (byte)Yx5200Query.FlashCurrentTrack => Yx5200MediaDevice.Flash,
            _ => 0
        };
        if (device == 0)
            return false;
        if (command <= (byte)Yx5200Query.FlashTrackCount)
        {
            int count = _media.GetTracks(device, Yx5200MediaKind.Index, 0).Count;
            if (count <= ushort.MaxValue) QueueResponse(command, (ushort)count);
        }
        else QueueResponse(command, _trackAddress.Device == device ? _trackIndex : (ushort)0);
        return true;
    }
}
