namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly RegisterConnections _registers;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    private readonly Scsp.Accurate? _accurate;
    private readonly byte[] _soundRam = new byte[SoundRamSize];
    private readonly Scsp.Dsp _dsp;
}
