namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Lfo
    {
        internal uint Counter;
        internal uint StartValue;
        internal byte State;
        internal byte Alfo;
        internal byte AlfoShift;
        internal Fp22_10 PlfoStep;
        internal uint PlfoScale;
        internal LfoType AlfoType;
        internal LfoType PlfoType;
        internal Action<Lfo> AlfoCalc = null!;
        internal Action<Lfo> PlfoCalc = null!;
    }
}
