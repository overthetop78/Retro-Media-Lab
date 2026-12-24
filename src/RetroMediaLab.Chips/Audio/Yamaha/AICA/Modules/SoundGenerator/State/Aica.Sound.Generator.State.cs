namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private readonly Aica _aica;
    private ulong _activeChannels;
    internal Action<short, short>? SampleOutput;
    private readonly Channel[] Channels = new Channel[ChannelCount];
}
