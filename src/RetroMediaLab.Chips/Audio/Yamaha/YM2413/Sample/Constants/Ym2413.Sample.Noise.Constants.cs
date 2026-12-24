namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int NoiseFractionBits = 16;
        private const uint NoiseIncrement = 1u << NoiseFractionBits;
        private const uint NoiseFractionMask = NoiseIncrement - 1;
        private const uint NoiseFeedbackPolynomial = 0x800302u;
    }
}
