using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly BandLimitedBuffer _output;
    private readonly short[] _audioBuffer = new short[Yx5200AudioConstants.AudioBufferLength];
    private short _previousLeft;
    private short _previousRight;

    public void Update(int outputSamples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(outputSamples);
        bool completed = false;
        try
        {
            short previousLeft = _previousLeft, previousRight = _previousRight;
            int samples = _output.ClocksNeeded(outputSamples);
            if (_playbackState == Yx5200PlaybackState.Playing)
            {
                int remaining = samples;
                uint clockOffset = 0;
                int transitionsWithoutProgress = 0;
                int transitionLimit = 0;
                while (remaining > 0 && _playbackState == Yx5200PlaybackState.Playing)
                {
                    int frames = Math.Min(remaining, _audioBuffer.Length / _track!.Channels);
                    int available = ReadPlaybackSamples(frames, out int channels, out bool ended);
                    MixPlaybackSamples(available, channels, clockOffset, ref previousLeft, ref previousRight);
                    int produced = available / channels;
                    clockOffset += (uint)produced;
                    remaining -= produced;
                    if (produced > 0) transitionsWithoutProgress = 0;
                    if (ended)
                    {
                        _output.EndFrame(clockOffset);
                        clockOffset = 0;
                        if (produced == 0 && transitionLimit == 0)
                            transitionLimit = Math.Max(1, _media.GetTracks(_selectedDevice, _trackAddress.Kind, _trackAddress.Folder).Count) + (_backgroundTrack is null ? 0 : 1);
                        if (produced == 0 && ++transitionsWithoutProgress > transitionLimit)
                        {
                            UnloadAllTracks();
                            break;
                        }
                        if (!FinishTrack()) break;
                        remaining = _output.ClocksNeeded(outputSamples);
                    }
                }
                if (_playbackState != Yx5200PlaybackState.Playing)
                    Silence(clockOffset, ref previousLeft, ref previousRight);
                samples = (int)clockOffset + (_playbackState != Yx5200PlaybackState.Playing ? _output.ClocksNeeded(outputSamples) : 0);
            }
            else Silence(0, ref previousLeft, ref previousRight);
            _previousLeft = previousLeft;
            _previousRight = previousRight;
            _output.EndFrame(unchecked((uint)samples));
            completed = true;
        }
        finally { if (!completed) UnloadAllTracks(); }
    }
}
