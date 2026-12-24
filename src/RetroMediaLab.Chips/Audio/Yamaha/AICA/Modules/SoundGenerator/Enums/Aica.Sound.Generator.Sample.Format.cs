namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private enum SampleFormat
    {
        Pcm16 = 0,
        Pcm8 = 1,
        Adpcm = 2,
        AdpcmStream = 3,
        Noise = 4
    }
}
