namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private enum EnvelopePhase : byte
        {
            Off = 0,
            Release = 1,
            Sustain = 2,
            Decay = 3,
            Attack = 4,
            Damp = 5
        }
    }
}
