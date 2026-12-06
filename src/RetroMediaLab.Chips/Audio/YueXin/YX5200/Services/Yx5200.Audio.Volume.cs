namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private byte _playbackVolume;

    private void MixPlaybackSamples(int available, int channels, uint clockOffset, ref short previousLeft, ref short previousRight)
    {
        if (_playbackVolume != 0 && _dacEnabled)
        {
            if (channels == 1)
                RenderMono(available, clockOffset, ref previousLeft, ref previousRight);
            else
                RenderStereo(available, clockOffset, ref previousLeft, ref previousRight);
        }
        else Silence(clockOffset, ref previousLeft, ref previousRight);
    }

    private void Silence(uint clockOffset, ref short previousLeft, ref short previousRight)
    {
        _output.AddDeltaFast(clockOffset, -previousLeft, -previousRight);
        previousLeft = previousRight = 0;
    }
}
