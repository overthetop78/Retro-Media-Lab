namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int SampleGeneratorCycleCount = 512;
    private const int SoundSampleCycleBits = 8;
    private const uint SoundSampleCycleCount = 1u << SoundSampleCycleBits;
    private const uint SoundSampleCycleMask = SoundSampleCycleCount - 1;
}
