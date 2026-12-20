using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private byte _adKey1;
    private byte _adKey2;
    private bool _interruptibleKeys;

    /// <summary>The host supplies the exact switched resistance and recognizes long presses.</summary>
    public void SetAdKeyResistance(int input, int? resistanceOhms, bool longPress = false)
    {
        if (input is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(input));
        ref byte previous = ref (input == 1 ? ref _adKey1 : ref _adKey2);
        if (resistanceOhms is null) { previous = 0; return; }
        int index = Array.IndexOf(Yx5200InputKeysConstants.Resistances, resistanceOhms.Value);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(resistanceOhms));
        byte key = (byte)(input == 1 ? index + 1 : 20 - index);
        if (previous == key && !longPress) return;
        previous = key;
        if (_playbackState == Yx5200PlaybackState.Sleeping && key != 2) return;
        switch (key)
        {
            case 1: _interruptibleKeys = !_interruptibleKeys; break;
            case 2: CycleDevice(); break;
            case 3: StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.RepeatAll); break;
            case 4: TogglePlayPause(); break;
            case 5: ExecuteCommand(longPress ? Yx5200Command.VolumeDown : Yx5200Command.PreviousTrack, 0); break;
            case 6: ExecuteCommand(longPress ? Yx5200Command.VolumeUp : Yx5200Command.NextTrack, 0); break;
            default:
                if (!_interruptibleKeys && _playbackState == Yx5200PlaybackState.Playing) return;
                ushort track = (ushort)(key <= 10 ? 11 - key : key - 6);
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
        var order = Yx5200InputKeysConstants.DeviceOrder;
        int current = _playbackState == Yx5200PlaybackState.Sleeping ? -1 : Array.IndexOf(order, _selectedDevice);
        for (int i = current + 1; i < order.Length; i++)
            if (_media.AvailableDevices.Contains(order[i])) { SelectDevice((ushort)order[i]); return; }
        Sleep();
    }
}
