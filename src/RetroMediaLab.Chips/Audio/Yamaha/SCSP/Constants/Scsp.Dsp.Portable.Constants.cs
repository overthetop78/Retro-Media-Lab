namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private const int PortableAddressBits = 20;
        private const int PortableArenaBytes = 16 * 1024 * 1024;
        private const int PortableServiceStride = 2;

        private enum PortableSpace : ulong { Temp = 1, Mems, Mixs, Exts, Coef, Madrs, Effects, Ram, Program }
        private const int PortableProgramSteps = 128;
        private const int PortablePageShift = 12;
        private const string PortableFrontendId = "2bfd15e2-239c-4c0f-a195-7ab4ad4b0d07";
        private const string PortableStateError = "Invalid SCSP DSP native state.";
    }
}
