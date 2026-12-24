namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private enum EnvelopePhase : byte
    {
        Attack = 0,
        Decay = 1,
        Sustain = 2,
        Release = 3
    }
}
