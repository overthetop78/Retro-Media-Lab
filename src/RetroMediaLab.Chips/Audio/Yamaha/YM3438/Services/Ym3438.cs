namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public Span<int> ChannelVolumes => _channelVolumes;

    public Ym3438()
    {
        Reset();
    }
}
