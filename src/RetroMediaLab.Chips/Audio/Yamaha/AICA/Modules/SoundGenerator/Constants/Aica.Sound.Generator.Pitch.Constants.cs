namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const float PitchCentsPerOctave = 1200f;
    private const int OctaveSignBit = 8;
    private const int OctaveEncodingRange = OctaveSignBit * 2;
    private const int AdpcmMaximumOctave = 1;
}
