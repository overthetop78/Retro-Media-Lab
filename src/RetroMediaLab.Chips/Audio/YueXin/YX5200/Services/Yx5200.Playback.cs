using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private Yx5200PlaybackState _playbackState;
    public Yx5200PlaybackState PlaybackState => _playbackState;

    private byte _playbackEnabled
    {
        get => _playbackState == Yx5200PlaybackState.Playing ? (byte)1 : (byte)0;
        set => _playbackState = value != 0 ? Yx5200PlaybackState.Playing : Yx5200PlaybackState.Stopped;
    }
    private byte _playbackLoop;

    private int ReadPlaybackSamples(int samples, out int channels, out bool ended)
    {
        IYx5200AudioPlayback track = _track!;
        int available = 0;
        ended = false;
        channels = track.Channels;
        int toRead = samples * channels;
        bool restartedWithoutProgress = false;
        while (available < toRead)
        {
            _cancellation.ThrowIfCancellationRequested();
            int read = track.ReadSamples(_audioBuffer.AsSpan(available, toRead - available));
            if (read > 0)
            {
                available += read;
                restartedWithoutProgress = false;
                continue;
            }
            if (_playbackLoop == 0 || track.HasError || restartedWithoutProgress)
            {
                ended = true;
                break;
            }
            track.SeekSample(0);
            restartedWithoutProgress = true;
        }
        return available;
    }
}
