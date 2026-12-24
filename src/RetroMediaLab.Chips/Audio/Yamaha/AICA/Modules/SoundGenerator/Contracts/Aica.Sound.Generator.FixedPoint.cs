namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private struct Fp22_10
    {
        internal uint Full;

        internal uint Fp
        {
            readonly get => Full & SamplePositionFractionMask;
        }

        internal uint Ip
        {
            readonly get => Full >> SamplePositionFractionBits;
            set => Full = (Full & SamplePositionFractionMask) | (value << SamplePositionFractionBits);
        }
    }
}
