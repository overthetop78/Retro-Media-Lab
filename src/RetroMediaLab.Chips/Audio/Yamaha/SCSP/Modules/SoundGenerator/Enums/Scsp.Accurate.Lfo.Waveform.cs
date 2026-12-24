namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private enum LfoWaveform : byte
        {
            Saw = 0,
            Square = 1,
            Triangle = 2,
            Noise = 3
        }
    }
}
