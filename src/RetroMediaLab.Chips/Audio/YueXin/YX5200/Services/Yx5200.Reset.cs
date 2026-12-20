using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    public void Reset()
    {
        UnloadAllTracks();
        ClearState();
        _playbackVolume = Yx5200AudioConstants.MaximumVolume;
        _dacEnabled = true;
        _adKey1 = _adKey2 = 0;
        _interruptibleKeys = true;
        _remoteNumber = 0;
        _remoteNumberPending = false;
        _amplifierEnabled = false;
        _amplifierGain = 0;
        _equalizerPreset = Enums.Yx5200EqualizerPreset.Normal;
        _equalizerAudioApplied = false;
        _mode = Yx5200PlaybackMode.Single;
        _randomSeed = 1;
        _selectedDevice = _media.AvailableDevices.Contains(Enums.Yx5200MediaDevice.Usb)
            ? Enums.Yx5200MediaDevice.Usb : _media.AvailableDevices.Contains(Enums.Yx5200MediaDevice.Sd)
                ? Enums.Yx5200MediaDevice.Sd : Enums.Yx5200MediaDevice.Flash;
        _trackAddress = new(_selectedDevice, Enums.Yx5200MediaKind.Index, 0, 0);
        if (_media.AvailableDevices.Count == 0) Sleep();
    }

    private void ClearState()
    {
        _rxCycle = _rxCounter = 0;
        _rxBuffer.AsSpan().Clear();
        _txBytes.Clear();
        HostTransmitOverflowed = false;
        _txByte = _txCycle = 0;
        _playbackState = Yx5200PlaybackState.Stopped;
        _playbackLoop = _playbackVolume = 0;
        _dacEnabled = false;
        _trackIndex = 0;
        _previousLeft = _previousRight = 0;
    }
}
