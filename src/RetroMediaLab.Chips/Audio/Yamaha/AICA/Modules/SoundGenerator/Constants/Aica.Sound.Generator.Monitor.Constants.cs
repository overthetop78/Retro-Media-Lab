namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const uint EnvelopeMonitorAddress = 0x2810;
    private const uint PositionMonitorAddress = 0x2814;
    private const int AegMonitorSaturationThreshold = 0x3BF;
    private const uint EnvelopeMonitorMaximum = 0x1FFF;
    private const uint PositionMonitorLeadSamples = 3;
}
