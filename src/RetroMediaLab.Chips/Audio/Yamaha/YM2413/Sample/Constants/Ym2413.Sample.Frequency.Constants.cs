namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int DoubledFrequencyBits = 10;
        private const uint DoubledFrequencyMask = (1u << DoubledFrequencyBits) - 1;
        private const uint DoubledFrequencyBlockMask = 7u << DoubledFrequencyBits;
        private const int FrequencyFractionBits = 12;
        private const int MaximumOctaveBlock = 7;
        private const int VibratoFrequencyGroupShift = 6;
        private const uint VibratoFrequencyGroupMask = 7u << VibratoFrequencyGroupShift;
    }
}
