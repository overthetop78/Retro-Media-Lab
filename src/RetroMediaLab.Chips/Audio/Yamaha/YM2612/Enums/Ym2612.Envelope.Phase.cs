namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private enum EnvelopePhase : byte
    {
        Off = 0,
        Release = 1,
        Sustain = 2,
        Decay = 3,
        Attack = 4
    }
}
