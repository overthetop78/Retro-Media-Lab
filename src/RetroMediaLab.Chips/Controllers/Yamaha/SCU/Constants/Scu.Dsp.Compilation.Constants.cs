namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const int DspBudgetGroupInstructions = 4;
    private const int DspBlockVariants = 2;
    private const int DspBitsPerByte = 8;
    private const int DspHardwareStateBytes = 72;
    private const int DspSign32ExtensionShift = 32;
    private const int DspPendingBranchInstructions = 2;
    private const int DspNativeEndInterrupt = 1;
    private const int DspNativeDmaBase = 2;
    private const int DspNativeEnd = 11;
    private const int DspNativeExitLabel = 0;
    private const int DspNativeReturnLabel = -1;
    private const int DspProgramWords = 256;
    private const int DspDataBankCount = 4;
    private const int DspDataBankWords = 64;
    private const int DspWordByteShift = 2;
    private const int DspInstructionGroupShift = 30;
    private const int DspInstructionClassShift = 28;
    private const int DspProgramAddressMask = 255;
    private const int DspCompiledBlockLength = 32;
    private const uint DspExecuteMask = 1u << 16;
    private const uint DspEndMask = 1u << 18;
    private const int DspOverflowFlagShift = 19;
    private const int DspCarryFlagShift = 20;
    private const int DspZeroFlagShift = 21;
    private const int DspSignFlagShift = 22;
    private const uint DspArithmeticFlagsMask = 0x780000;
    private const uint DspLogicFlagsMask = 0x700000;
}
