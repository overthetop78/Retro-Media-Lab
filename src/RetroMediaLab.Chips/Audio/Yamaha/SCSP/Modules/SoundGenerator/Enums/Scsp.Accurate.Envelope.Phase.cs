namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private enum EnvelopePhase : byte
        {
            Attack = 0,
            Decay1 = 1,
            Decay2 = 2,
            Release = 3
        }
    }
}
