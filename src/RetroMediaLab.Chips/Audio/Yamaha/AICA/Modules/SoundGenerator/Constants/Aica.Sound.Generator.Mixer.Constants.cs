namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const int MixerDspInputCount = 16;
    private const int MixerEffectOutputCount = 16;
    private const int VolumeTableEntries = (int)PanLevelMask + 1;
    private const double MasterVolumeStepsPerDoubling = 2.0;
    private const int MixerVolumeFractionBits = 15;
    private const int MixerChannelSampleShift = 4;
    private const int MixerEnvelopeLevelShift = 2;
    private const int MixerDirectOutputShift = MixerVolumeFractionBits + MixerChannelSampleShift;
    private const int MixerMonoAverageShift = 1;
    private const int MixerDacReductionShift = 2;
    private const int MixerDspSignExtensionShift = 12;
}
