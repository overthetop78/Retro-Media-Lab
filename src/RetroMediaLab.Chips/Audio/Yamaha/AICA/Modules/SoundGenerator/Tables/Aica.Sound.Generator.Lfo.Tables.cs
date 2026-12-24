namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private static readonly byte[] LfoWaveforms = CreateLfoWaveforms();

    private static byte[] CreateLfoWaveforms()
    {
        var values = new byte[LfoWaveformCount * LfoPhaseCount];
        for (int phase = 0; phase < LfoPhaseCount; phase++)
        {
            values[((int)LfoType.Sawtooth << LfoPhaseBits) | phase] = (byte)phase;
            values[((int)LfoType.Square << LfoPhaseBits) | phase] = (byte)((phase & 0x80) != 0 ? 255 : 0);
            values[((int)LfoType.Triangle << LfoPhaseBits) | phase] =
                (byte)(((phase & 0x7f) ^ ((phase & 0x80) != 0 ? 0x7f : 0)) << 1);
            values[((int)LfoType.Random << LfoPhaseBits) | phase] =
                unchecked((byte)((uint)phase * RandomFactor + RandomTerm));
        }
        return values;
    }

    private sealed partial class Lfo
    {
        internal static readonly Action<Lfo>[] AlfoWaveCalc = new Action<Lfo>[LfoWaveformCount];
        internal static readonly Action<Lfo>[] PlfoWaveCalc = new Action<Lfo>[LfoWaveformCount];
    }
}
