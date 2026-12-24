namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int LegacyEnvelopeRateCount = 96;
    private const int LegacyLfoRateCount = 32;
    private const int LegacyTotalLevelCount = 256;
    private const int LegacySampleRate = 44100;
    private const int LegacyTotalLevelUnit = 1 << 10;
    private const int LegacyFrequencyFractionBits = 10;
    private const int LegacyEnvelopeFractionBits = 10;
    private const int LegacyEnvelopeLength = 1 << 10;
    private const int LegacyEnvelopeMask = LegacyEnvelopeLength - 1;
    private const int LegacyEnvelopeAttackStart = 0;
    private const int LegacyEnvelopeDecayStart = LegacyEnvelopeLength << LegacyEnvelopeFractionBits;
    private const int LegacyEnvelopeAttackEnd = LegacyEnvelopeDecayStart - 1;
    private const int LegacyEnvelopeDecayEnd = ((2 * LegacyEnvelopeLength) << LegacyEnvelopeFractionBits) - 1;
    private const int LegacyLfoLength = 1 << 10;
    private const int LegacyLfoMask = LegacyLfoLength - 1;
    private const int LegacyLfoFractionBits = 10;
    private const int LegacyRamMask = 0x80000 - 1;
    private const int LegacyAttackRate = 8 * LegacySampleRate;
    private const int LegacyDecayRate = 12 * LegacyAttackRate;
    private const uint LegacyKeyScaleDisabled = 4;
}
