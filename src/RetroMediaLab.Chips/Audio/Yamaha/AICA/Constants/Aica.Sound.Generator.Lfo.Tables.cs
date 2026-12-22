namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private static readonly byte[] LfoWaveforms = CreateLfoWaveforms();

    private static byte[] CreateLfoWaveforms()
    {
        var values = new byte[4 * 256];
        for (int phase = 0; phase < 256; phase++)
        {
            values[((int)LfoType.Sawtooth << 8) | phase] = (byte)phase;
            values[((int)LfoType.Square << 8) | phase] = (byte)((phase & 0x80) != 0 ? 255 : 0);
            values[((int)LfoType.Triangle << 8) | phase] =
                (byte)(((phase & 0x7f) ^ ((phase & 0x80) != 0 ? 0x7f : 0)) << 1);
            values[((int)LfoType.Random << 8) | phase] =
                unchecked((byte)((uint)phase * RandomFactor + RandomTerm));
        }
        return values;
    }
}
