namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private enum PortableSpace : ulong { Temp = 1, Mems, Mixs, Exts, Coef, Madrs, Effects, Ram, Program }
    }
}
