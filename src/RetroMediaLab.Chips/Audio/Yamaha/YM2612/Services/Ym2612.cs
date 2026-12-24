namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{

    public Span<int> ChannelVolumes => _channelVolumes;

    static Ym2612() => InitializeSynthesisTables();

    public Ym2612()
    {
        _state = new State();
        Configure(Discrete);
        Reset();
    }

}
