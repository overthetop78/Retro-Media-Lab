namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const int TotalLevelBandCount = 13;
    private const int TotalLevelSignCount = 2;
    private const int TotalLevelResolution = 256;
    private const int TotalLevelTableLength = TotalLevelBandCount * TotalLevelSignCount * TotalLevelResolution;
    private const int WaveformLength = 1 << 10;
    private const int LfoFrequencyBitCount = 7;
    private const int LfoFrequencyCount = 1 << LfoFrequencyBitCount;
    private const int LfoDepthCount = 8;
    private const int LfoPeriodStepCount = 32;
    private const int LfoQuarterStepCount = LfoPeriodStepCount / 4;
    private const int LfoLookupLength = LfoFrequencyCount * LfoDepthCount * LfoPeriodStepCount;
    private const int EnvelopeAttenuationShift = 3;
    private const int WaveformPhaseShift = 10;
    private const uint WaveformIndexMask = WaveformLength - 1;
    private const uint SilentEnvelopeThreshold = TotalLevelTableLength >> EnvelopeAttenuationShift;
    private const int DisabledFeedbackShift = 10;
}
