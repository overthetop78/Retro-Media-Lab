using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{

    /// <summary>The host supplies the exact switched resistance and recognizes long presses.</summary>
    public void SetAdKeyResistance(int input, int? resistanceOhms, bool longPress = false)
    {
        if (input is not (Yx5200InputKeysConstants.FirstInput or Yx5200InputKeysConstants.SecondInput)) throw new ArgumentOutOfRangeException(nameof(input));
        ref byte previous = ref (input == Yx5200InputKeysConstants.FirstInput ? ref _adKey1 : ref _adKey2);
        if (resistanceOhms is null) { previous = 0; return; }
        int index = Array.IndexOf(Yx5200InputKeysTables.Resistances, resistanceOhms.Value);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(resistanceOhms));
        byte key = (byte)(input == Yx5200InputKeysConstants.FirstInput ? index + 1 : Yx5200InputKeysConstants.LastSecondInputKey - index);
        if (previous == key && !longPress) return;
        previous = key;
        if (_playbackState == Yx5200PlaybackState.Sleeping && key != (byte)Yx5200AdKey.CycleDevice) return;
        switch (key)
        {
            case (byte)Yx5200AdKey.ToggleInterruptMode: _interruptibleKeys = !_interruptibleKeys; break;
            case (byte)Yx5200AdKey.CycleDevice: CycleDevice(); break;
            case (byte)Yx5200AdKey.RepeatAll: StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.RepeatAll); break;
            case (byte)Yx5200AdKey.PlayPause: TogglePlayPause(); break;
            case (byte)Yx5200AdKey.Previous: ExecuteCommand(longPress ? Yx5200Command.VolumeDown : Yx5200Command.PreviousTrack, 0); break;
            case (byte)Yx5200AdKey.Next: ExecuteCommand(longPress ? Yx5200Command.VolumeUp : Yx5200Command.NextTrack, 0); break;
            default:
                if (!_interruptibleKeys && _playbackState == Yx5200PlaybackState.Playing) return;
                ushort track = (ushort)(key <= Yx5200InputKeysConstants.LastFirstInputKey ? Yx5200InputKeysConstants.FirstInputTrackBase - key : key - Yx5200InputKeysConstants.SecondInputTrackBias);
                ExecuteCommand(longPress ? Yx5200Command.RepeatTrack : Yx5200Command.PlayTrack, track);
                break;
        }
    }

    private void TogglePlayPause()
    {
        if (_playbackState == Yx5200PlaybackState.Playing)
            ExecuteCommand(Yx5200Command.Pause, 0);
        else if (_playbackState == Yx5200PlaybackState.Paused)
            ExecuteCommand(Yx5200Command.Resume, 0);
        else if (_playbackState == Yx5200PlaybackState.Stopped)
            StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.Single);
    }

    private void CycleDevice()
    {
        var order = Yx5200InputKeysTables.DeviceOrder;
        int current = _playbackState == Yx5200PlaybackState.Sleeping ? -1 : Array.IndexOf(order, _selectedDevice);
        for (int i = current + 1; i < order.Length; i++)
            if (_media.AvailableDevices.Contains(order[i])) { SelectDevice((ushort)order[i]); return; }
        Sleep();
    }
}
