namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int EnvelopeResolutionMask = ~3;
        private const int SustainResolutionMask = ~7;
        private const uint EnvelopeRateStepMask = 15u;
        private const uint ImmediateAttackRate = 16u + 60u;
        private const uint FastAttackRate = 16u + 48u;
        private const byte ImmediateAttackShift = 13;
        private const int FastAttackTableOffset = 4 * 16;
        private const uint SustainedReleaseRate = 16u + (5u << 2);
        private const uint NormalReleaseRate = 16u + (7u << 2);
        private const uint DampRate = 16u + (12u << 2);
        private const int EnvelopeRateOffset = 16;
        private const int EnvelopeRateShift = 2;
        private const int EnvelopeMaximum = (1 << 7) - 1;
    }
}
