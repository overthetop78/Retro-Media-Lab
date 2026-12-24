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

    private void RenderStereo(int available, uint clock, ref short previousLeft, ref short previousRight)
    {
        int volume = _playbackVolume;
        if (volume == Yx5200AudioConstants.MaximumVolume)
        {
            for (int i = 0; i < available; i += 2)
            {
                short left = _audioBuffer[i];
                short right = _audioBuffer[i + 1];
                _output.AddDeltaFast(clock++, left - previousLeft, right - previousRight);
                previousLeft = left;
                previousRight = right;
            }
            return;
        }
        for (int i = 0; i < available; i += 2)
        {
            short left = unchecked((short)(_audioBuffer[i] * volume / Yx5200AudioConstants.MaximumVolume));
            short right = unchecked((short)(_audioBuffer[i + 1] * volume / Yx5200AudioConstants.MaximumVolume));
            _output.AddDeltaFast(clock++, left - previousLeft, right - previousRight);
            previousLeft = left;
            previousRight = right;
        }
    }
}
