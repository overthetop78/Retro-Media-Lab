using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private bool MoveTrack(bool previous)
    {
        if (_trackIndex == 0) return true;
        IReadOnlyList<ushort> tracks = _media.GetTracks(_selectedDevice, _trackAddress.Kind, _trackAddress.Folder);
        int current = -1;
        for (int i = 0; i < tracks.Count; i++)
            if (tracks[i] == _trackIndex) { current = i; break; }
        if (current < 0) return true;
        int next = current + (previous ? -1 : 1);
        if (next < 0 || next >= tracks.Count)
        {
            if (_mode is not (Yx5200PlaybackMode.RepeatAll or Yx5200PlaybackMode.RepeatFolder)) return true;
            next = previous ? tracks.Count - 1 : 0;
        }
        return LoadAddress(_trackAddress with { Index = tracks[next] }, _playbackLoop);
    }

    private bool StartCatalog(Yx5200MediaKind kind, ushort folder, Yx5200PlaybackMode mode)
    {
        IReadOnlyList<ushort> tracks = _media.GetTracks(_selectedDevice, kind, folder);
        if (tracks.Count == 0) { QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.MediaUnavailable); return false; }
        _mode = mode;
        if (mode == Yx5200PlaybackMode.Random) _randomSeed = System.Random.Shared.Next();
        return LoadAddress(new(_selectedDevice, kind, folder, tracks[0]), 0);
    }

    private bool FinishTrack()
    {
        if (_backgroundTrack is not null) return StopAdvertisement();
        ushort finished = _trackIndex;
        byte response = _trackAddress.Device switch
        {
            Yx5200MediaDevice.Usb => Yx5200UartConstants.UsbTrackFinishedResponse,
            Yx5200MediaDevice.Sd => Yx5200UartConstants.SdTrackFinishedResponse,
            Yx5200MediaDevice.Flash => Yx5200UartConstants.FlashTrackFinishedResponse,
            _ => 0
        };
        if (response != 0) QueueResponse(response, finished);
        if (_mode is Yx5200PlaybackMode.RepeatAll or Yx5200PlaybackMode.RepeatFolder)
            return MoveTrack(false) && _track is not null;
        if (_mode == Yx5200PlaybackMode.Random)
        {
            IReadOnlyList<ushort> tracks = _media.GetTracks(_selectedDevice, _trackAddress.Kind, _trackAddress.Folder);
            if (tracks.Count != 0)
            {
                // Host emulation policy, not a claim about the undocumented hardware PRNG.
                var random = new System.Random(_randomSeed);
                int next = random.Next(tracks.Count);
                _randomSeed = random.Next();
                return LoadAddress(_trackAddress with { Index = tracks[next] }, 0);
            }
        }
        UnloadTrack();
        return false;
    }
}
