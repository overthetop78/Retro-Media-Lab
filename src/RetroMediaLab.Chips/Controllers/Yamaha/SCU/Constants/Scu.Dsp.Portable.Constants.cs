namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private const string DspPortableStateError = "Invalid SCU DSP native state.";
    private const ulong DspPortableDataSpace = 1;
    private const int DspPortableT0Shift = 23;
    private const uint DspPortableLoopTargetMask = 0x08000000;
    private const ulong DspPortableProgramSpace = 2;
    private const ulong DspPortableFetchedMode = 1;
    private const int DspPortableLengthShift = 1;
    private enum DspPortableHelper { Dma, EndInterrupt }
    private const string DspPortableFrontendId = "a6795078-53e7-4c62-a1ae-554f2af9e899";
    private const uint DspPortableHotThreshold = 2;
    private const uint DspPortableRetryDispatches = 64;
    private const int DspPortableMaximumBindings = 4096;
    private const int DspPortableDataPageShift = 10;
    private const int DspPortableCodePageShift = 2;
    private const int DspPortableDataBytes = DspDataBankCount * DspDataBankWords * sizeof(uint);
}
