using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{

    public void PressInfraredKey(Yx5200InfraredKey key, bool longPress = false)
    {
        if (!Enum.IsDefined(key)) throw new ArgumentOutOfRangeException(nameof(key));
        if (_playbackState == Yx5200PlaybackState.Sleeping && key != Yx5200InfraredKey.CycleDevice) return;
        if (key <= Yx5200InfraredKey.Digit9)
        {
            int number = _remoteNumber * 10 + (byte)key;
            if (number > Yx5200MediaConstants.MaximumTrackIndex) { _remoteNumber = 0; _remoteNumberPending = false; QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.ParameterOutOfRange); return; }
            _remoteNumber = (ushort)number;
            _remoteNumberPending = true;
            return;
        }
        switch (key)
        {
            case Yx5200InfraredKey.ToggleInterruptMode: _interruptibleKeys = !_interruptibleKeys; break;
            case Yx5200InfraredKey.CycleDevice: CycleDevice(); break;
            case Yx5200InfraredKey.RepeatAll: StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.RepeatAll); break;
            case Yx5200InfraredKey.Previous:
                ExecuteCommand(longPress ? Yx5200Command.VolumeDown : Yx5200Command.PreviousTrack, 0); break;
            case Yx5200InfraredKey.Next:
                ExecuteCommand(longPress ? Yx5200Command.VolumeUp : Yx5200Command.NextTrack, 0); break;
            case Yx5200InfraredKey.PlayPause: TogglePlayPause(); break;
            case Yx5200InfraredKey.VolumeDown: ExecuteCommand(Yx5200Command.VolumeDown, 0); break;
            case Yx5200InfraredKey.VolumeUp: ExecuteCommand(Yx5200Command.VolumeUp, 0); break;
            case Yx5200InfraredKey.Equalizer: SetEqualizer((ushort)(((int)_equalizerPreset + 1) % Yx5200AudioConstants.EqualizerPresetCount)); break;
            case Yx5200InfraredKey.Sleep: Sleep(); break;
            case Yx5200InfraredKey.Confirm:
                if (_remoteNumberPending && (_interruptibleKeys || _playbackState != Yx5200PlaybackState.Playing))
                    ExecuteCommand(Yx5200Command.PlayTrack, _remoteNumber);
                _remoteNumber = 0;
                _remoteNumberPending = false;
                break;
        }
    }
}
