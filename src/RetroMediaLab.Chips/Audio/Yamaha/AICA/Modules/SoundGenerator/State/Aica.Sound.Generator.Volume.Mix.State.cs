namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private struct VolumeMix
    {
        internal uint DlAtt;
        internal uint DrAtt;
        internal uint DspAtt;
        internal int* DspOut;
    }
}
