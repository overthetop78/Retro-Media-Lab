namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    private const int ChannelCount = 4;
    private const int ToneChannelCount = ChannelCount - 1;
    private const int StereoChannelCount = 2;
    private const int RegistersPerChannel = 2;
    private const int FullAmplification = 100;
    private const int NominalVoiceAmplitude = 2800;
    private const int PanningLeftShift = ChannelCount;
    private const int InputClockDivider = 16;
    private const int MaximumTonePeriod = 1024;
    private const int MaximumClockMultiplier = int.MaxValue / (InputClockDivider * MaximumTonePeriod);
    private const int RegisterCount = ChannelCount * RegistersPerChannel;
    private const int StereoValueCount = ChannelCount * StereoChannelCount;
    private const int RegisterSelectMask = RegisterCount - 1;
    private const int AttenuationMask = 15;
    private const int TonePeriodMask = MaximumTonePeriod - 1;
    private const int NoiseControlRegisterIndex = ToneChannelCount * RegistersPerChannel;
    private const int NoiseControlMask = 7;
    private const int NoiseRateMask = 3;
    private const int ToneLinkedNoiseRate = 3;
    private const int FixedNoisePeriod = 16;
    private const int ContextSignature = 0x31534750; // Historical on-wire signature: PGS1.
    private const int ContextTypeOffset = sizeof(int);
    private const int ContextClockRatioOffset = ContextTypeOffset + sizeof(int);
    private const int ContextClocksOffset = ContextClockRatioOffset + sizeof(int);
    private const int ContextLatchOffset = ContextClocksOffset + sizeof(int);
    private const int ContextNoiseOffset = ContextLatchOffset + sizeof(int);
    private const int RegistersOffset = ContextNoiseOffset + sizeof(int);
    private const int IncrementsOffset = RegistersOffset + RegisterCount * sizeof(int);
    private const int CountersOffset = IncrementsOffset + ChannelCount * sizeof(int);
    private const int PolaritiesOffset = CountersOffset + ChannelCount * sizeof(int);
    private const int OutputsOffset = PolaritiesOffset + ChannelCount * sizeof(int);
    private const int DeltasOffset = OutputsOffset + StereoValueCount * sizeof(int);
    public const int ContextSize = DeltasOffset + StereoValueCount * sizeof(int);
    private const int DiscreteNoiseShiftBit = 14;
    private const int IntegratedNoiseShiftBit = 15;
    private const int ResetRegisterLatch = 3;
    private const int NoiseChannelIndex = ToneChannelCount;
    private const int WhiteNoiseModeBit = 4;
    private const int DiscreteNoiseTapDistance = 1;
    private const int IntegratedNoiseTapDistance = 3;
    private const uint LatchDataFlag = 0x80;
    private const int LatchRegisterShift = 4;
    private const int RegisterChannelShift = 1;
    private const int FirstToneRegisterIndex = 0;
    private const int SecondToneRegisterIndex = RegistersPerChannel;
    private const int LastToneRegisterIndex = (ToneChannelCount - 1) * RegistersPerChannel;
    private const int LastToneChannelIndex = ToneChannelCount - 1;
    private const int ToneLowDataMask = 0x0f;
    private const int ToneHighDataMask = 0x3f;
    private const int ToneHighPeriodMask = 0x3f0;
    private const int ToneDataShift = 4;
    private const int NoiseOutputBit = 1;
}
