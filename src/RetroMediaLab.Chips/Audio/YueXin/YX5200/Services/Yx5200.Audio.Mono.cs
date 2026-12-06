using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private void RenderMono(int available, uint clock, ref short previousLeft, ref short previousRight)
    {
        int volume = _playbackVolume;
        if (volume == Yx5200AudioConstants.MaximumVolume)
        {
            for (int i = 0; i < available; i += 1)
            {
                short left = _audioBuffer[i];
                short right = left;
                _output.AddDeltaFast(clock++, left - previousLeft, right - previousRight);
                previousLeft = left;
                previousRight = right;
            }
            return;
        }
        for (int i = 0; i < available; i += 1)
        {
            short left = unchecked((short)(_audioBuffer[i] * volume / Yx5200AudioConstants.MaximumVolume));
            short right = left;
            _output.AddDeltaFast(clock++, left - previousLeft, right - previousRight);
            previousLeft = left;
            previousRight = right;
        }
    }
}
