using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private void ProcessReceivedCommand()
    {
        byte command = _rxBuffer[Yx5200UartConstants.CommandOffset];
        ushort parameter = BinaryPrimitives.ReadUInt16BigEndian(_rxBuffer.AsSpan(5, 2));
        bool feedback = _rxBuffer[Yx5200UartConstants.FeedbackOffset] != 0;
        switch (command)
        {
            case 0x42: QueueResponse(command, (ushort)_playbackState); return;
            case 0x43: QueueResponse(command, _playbackVolume); return;
            case 0x44: QueueResponse(command, (ushort)_equalizerPreset); return;
        }
        if (ProcessMediaQuery(command)) return;
        if (_playbackState == Yx5200PlaybackState.Sleeping && command is not (9 or 12))
        {
            QueueResponse(0x40, 2);
            return;
        }
        bool accepted = ExecuteCommand((Yx5200Command)command, parameter);
        if (accepted && feedback) QueueResponse(0x41, 0);
    }

    private bool ExecuteCommand(Yx5200Command command, ushort parameter)
    {
        switch (command)
        {
            case Yx5200Command.NextTrack: return MoveTrack(false);
            case Yx5200Command.PreviousTrack: return MoveTrack(true);
            case Yx5200Command.PlayTrack:
            case Yx5200Command.RepeatTrack:
                if (parameter == 0 || parameter > Yx5200Constants.MaximumTrackIndex) break;
                _mode = command == Yx5200Command.RepeatTrack ? Yx5200PlaybackMode.RepeatOne : Yx5200PlaybackMode.Single;
                return LoadAddress(new(_selectedDevice, Yx5200MediaKind.Index, 0, parameter), (byte)(_mode == Yx5200PlaybackMode.RepeatOne ? 1 : 0));
            case Yx5200Command.VolumeUp:
                if (_playbackVolume < Yx5200AudioConstants.MaximumVolume) _playbackVolume++;
                return true;
            case Yx5200Command.VolumeDown:
                if (_playbackVolume > 0) _playbackVolume--;
                return true;
            case Yx5200Command.SetVolume:
                if (parameter > Yx5200AudioConstants.MaximumVolume) break;
                _playbackVolume = (byte)parameter;
                return true;
            case Yx5200Command.Sleep: Sleep(); return true;
            case Yx5200Command.SetAmplifier: return SetAmplifier(parameter);
            case Yx5200Command.SetEqualizer: return SetEqualizer(parameter);
            case Yx5200Command.SelectDevice: return SelectDevice(parameter);
            case Yx5200Command.Reset: Reset(); return true;
            case Yx5200Command.Resume:
                if (_track is not null && _playbackState == Yx5200PlaybackState.Paused)
                    _playbackState = Yx5200PlaybackState.Playing;
                return true;
            case Yx5200Command.Pause:
                if (_playbackState == Yx5200PlaybackState.Playing) _playbackState = Yx5200PlaybackState.Paused;
                return true;
            case Yx5200Command.PlayFolderTrack:
                return PlayFolder((ushort)(parameter >> 8), (ushort)(parameter & 255), 99, 255);
            case Yx5200Command.PlayLargeFolderTrack:
                return PlayFolder((ushort)(parameter >> 12), (ushort)(parameter & 4095), 15, 4095);
            case Yx5200Command.PlayMp3Track:
                if (parameter == 0) break;
                _mode = Yx5200PlaybackMode.Single;
                return LoadAddress(new(_selectedDevice, Yx5200MediaKind.Mp3, 0, parameter), 0);
            case Yx5200Command.RepeatAll:
                if (parameter == 1) return StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.RepeatAll);
                if (parameter != 0) break;
                _mode = Yx5200PlaybackMode.Single; _playbackLoop = 0;
                return true;
            case Yx5200Command.RepeatFolder:
                if (parameter == 0 || parameter > 99) break;
                return StartCatalog(Yx5200MediaKind.Folder, parameter, Yx5200PlaybackMode.RepeatFolder);
            case Yx5200Command.Random:
                return StartCatalog(Yx5200MediaKind.Index, 0, Yx5200PlaybackMode.Random);
            case Yx5200Command.PlayAdvertisement: return StartAdvertisement(parameter);
            case Yx5200Command.StopAdvertisement: return StopAdvertisement();
            case Yx5200Command.Stop: UnloadAllTracks(); return true;
            case Yx5200Command.SetLoop:
                if (_playbackState == Yx5200PlaybackState.Playing)
                {
                    _playbackLoop = (byte)((parameter & 1) ^ 1);
                    _mode = _playbackLoop != 0 ? Yx5200PlaybackMode.RepeatOne : Yx5200PlaybackMode.Single;
                }
                return true;
            case Yx5200Command.SetAudioEnabled:
                _dacEnabled = (parameter & 1) == 0;
                return true;
            default:
                QueueResponse(0x40, 3);
                return false;
        }
        QueueResponse(0x40, 5);
        return false;
    }
}
