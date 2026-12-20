using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly IYx5200MediaProvider _media;
    private IYx5200AudioPlayback? _track;
    private ushort _trackIndex;

    private void LoadTrack(ushort index, byte playbackLoop)
    {
        UnloadTrack();
        IYx5200AudioPlayback? playback = null;
        bool transferred = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            if (!_media.OpenTrack(_trackAddress with { Index = index }, _cancellation, out playback)) return;
            if (playback is not null && playback.Channels > 0 && playback.Channels <= Yx5200AudioConstants.MaximumChannels)
            {
                _equalizerAudioApplied = playback.TrySetEqualizer(_equalizerPreset);
                _output.SetRates(playback.SampleRate, _sampleRate);
                _trackIndex = index;
                _playbackState = Yx5200PlaybackState.Playing;
                _playbackLoop = playbackLoop;
                _track = playback;
                transferred = true;
            }
        }
        finally { if (!transferred) playback?.Dispose(); }
    }

    private void UnloadTrack()
    {
        IYx5200AudioPlayback? playback = _track;
        try { playback?.Dispose(); }
        finally
        {
            _track = null;
            _equalizerAudioApplied = false;
            _playbackState = Yx5200PlaybackState.Stopped;
            _trackIndex = 0;
        }
    }

    public void Dispose() => UnloadAllTracks();
}
