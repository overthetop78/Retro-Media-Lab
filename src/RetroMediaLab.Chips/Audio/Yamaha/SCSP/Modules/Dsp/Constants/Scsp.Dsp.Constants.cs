namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private const int ProgramStepCount = 128;
        private const int TempRegisterCount = 128;
        private const int CoefficientCount = 64;
        private const int MemoryAddressCount = 32;
        private const int MemoryRegisterCount = 32;
        private const int MixRegisterCount = 16;
        private const int EffectRegisterCount = 16;
        private const int ExternalInputCount = 2;
    }
}
