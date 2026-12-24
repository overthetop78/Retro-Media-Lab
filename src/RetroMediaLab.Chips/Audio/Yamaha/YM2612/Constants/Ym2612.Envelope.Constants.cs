namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const uint EnvelopeTickSamples = 3u;
    private const uint EnvelopeCounterPeriod = 4096u;
    private const uint MaximumEnvelopeRegisterRate = 94u;
    private const byte KeyScaleRateShiftMask = 3;
    private const byte EffectiveKeyScaleRateMask = 0x1F;
    private const byte MaximumEnvelopeStepSelector = 144;
    private const int EnvelopeMaximum = (1 << 10) - 1;
    private const int SsgHoldMask = 1;
    private const int SsgAlternateMask = 2;
    private const int SsgInvertMask = 4;
    private const int SsgEnableMask = 8;
    private const int SsgVolumeLimit = 512;
}
