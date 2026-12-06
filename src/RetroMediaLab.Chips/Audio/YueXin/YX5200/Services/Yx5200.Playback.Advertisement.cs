using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private IYx5200AudioPlayback? _backgroundTrack;
    private Yx5200MediaAddress _backgroundAddress;
    private Yx5200PlaybackMode _backgroundMode;
    private byte _backgroundLoop;

    private bool StartAdvertisement(ushort index)
    {
        if (_playbackState != Yx5200PlaybackState.Playing || _backgroundTrack is not null)
        {
            QueueResponse(0x40, 7);
            return false;
        }
        if (index == 0) { QueueResponse(0x40, 5); return false; }
        IYx5200AudioPlayback background = _track!;
        Yx5200MediaAddress address = _trackAddress;
        Yx5200PlaybackMode mode = _mode;
        byte loop = _playbackLoop;
        _track = null;
        _trackIndex = 0;
        bool transferred = false;
        try
        {
            _trackAddress = new(_selectedDevice, Yx5200MediaKind.Advertisement, 0, index);
            LoadTrack(index, 0);
            if (_track is null) { QueueResponse(0x40, 6); return false; }
            _backgroundTrack = background;
            _backgroundAddress = address;
            _backgroundMode = mode;
            _backgroundLoop = loop;
            _mode = Yx5200PlaybackMode.Single;
            transferred = true;
            return true;
        }
        finally
        {
            if (!transferred)
            {
                _track = background;
                _trackIndex = address.Index;
                _trackAddress = address;
                _playbackLoop = loop;
                _mode = mode;
                _playbackState = Yx5200PlaybackState.Playing;
                _equalizerAudioApplied = background.TrySetEqualizer(_equalizerPreset);
                _output.SetRates(background.SampleRate, _sampleRate);
            }
        }
    }

    private bool StopAdvertisement()
    {
        if (_backgroundTrack is null) return true;
        UnloadTrack();
        _track = _backgroundTrack;
        _backgroundTrack = null;
        _trackAddress = _backgroundAddress;
        _trackIndex = _trackAddress.Index;
        _mode = _backgroundMode;
        _playbackLoop = _backgroundLoop;
        _playbackState = Yx5200PlaybackState.Playing;
        _equalizerAudioApplied = _track.TrySetEqualizer(_equalizerPreset);
        _output.SetRates(_track.SampleRate, _sampleRate);
        return true;
    }

    private void ClearBackground()
    {
        var playback = _backgroundTrack;
        try { playback?.Dispose(); }
        finally { _backgroundTrack = null; }
    }

    private void UnloadAllTracks()
    {
        try { UnloadTrack(); }
        finally { ClearBackground(); }
    }
}
