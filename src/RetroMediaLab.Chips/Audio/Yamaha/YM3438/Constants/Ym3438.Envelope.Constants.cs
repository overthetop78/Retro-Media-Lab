namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const int EnvelopeLevelMask = 1023;
    private const int EnvelopeOffMask = 1008;
    private const int SsgLevelLimit = 512;
    private const int SsgLevelShift = 9;
    private const int AttackIncrementShift = 5;
    private const int SustainLevelCompareShift = 4;
    private const int SustainRegisterScaleShift = 1;
    private const int SsgIncrementShift = 2;
    private const int TotalLevelShift = 3;
    private const int EnvelopeRateMaximum = 63;
    private const int EnvelopeHighRateThreshold = 48;
    private const int EnvelopeRateIndexMask = 3;
    private const int EnvelopeRateIndexShift = 2;
    private const int EnvelopeRateSumMask = 15;
    private const int EnvelopeUnconditionalStep = 12;
    private const int EnvelopeHighBitStep = 13;
    private const int EnvelopeLowBitStep = 14;
    private const uint EnvelopeHighRateBias = 11u;
    private const int EnvelopeMaximumIncrement = 4;
    private const int EnvelopeHalfRateMaximum = 31;
    private const int KeyScaleShiftMask = 3;
    private const uint EnvelopeAdsrDelay = 22u;
    private const uint EnvelopeOutputDelay = 23u;
    private const uint CsmChannelIndex = 2u;
    private const uint CsmOutputChannelIndex = CsmChannelIndex + 1;
    private const uint SecondOperatorKeyOffset = ChannelCount * 2u;
    private const uint ThirdOperatorKeyOffset = ChannelCount;
    private const uint FourthOperatorKeyOffset = ChannelCount * 3u;
    private const int SsgHoldMask = 1;
    private const int SsgAlternateMask = 2;
    private const int SsgInvertMask = 4;
    private const int SsgEnableMask = 8;
    private const int SsgShapeMask = 7;
    private const int SsgRepeatHoldMask = SsgHoldMask | SsgAlternateMask;
    private const int SsgInvertedHoldShape = SsgHoldMask | SsgInvertMask;
    private const int SsgEnableShift = 3;
    private const int SsgInvertShift = 2;
}
