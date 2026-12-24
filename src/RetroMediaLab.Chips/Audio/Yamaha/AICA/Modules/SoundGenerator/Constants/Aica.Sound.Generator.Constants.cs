namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const int NoiseSampleShift = 16;
    private const int Pcm8ExpansionShift = 8;
    private const int OutputSampleRate = 44100;
    private const int SamplePositionFractionBits = 10;
    private const int SamplePositionUnit = 1 << SamplePositionFractionBits;
    private const uint SamplePositionFractionMask = SamplePositionUnit - 1;
    private const int SampleFormatCount = (int)SampleFormat.Noise + 1;
    private const int ChannelCount = 64;
    private const int ChannelRegisterBytes = 0x80;
    private const int EgStepBits = 16;
    private const int AegAttackShift = 16;
    private const uint PanLevelMask = 0xF;
    private const uint PanDirectionMask = 0x10;
    private const double TotalLevelStepsPerDoubling = 16.0;
    private const int TotalLevelTableEntries = byte.MaxValue + 1;
    private const uint TotalLevelMaximumAttenuation = TotalLevelTableEntries - 1;
    private const uint RandomFactor = 0x41c64e6d;
    private const uint RandomTerm = 0x3039;
    private const double EnvelopeAllSteps = ((double)AegMaximumAttenuation + 1) * (1 << EgStepBits) - 1;
}
