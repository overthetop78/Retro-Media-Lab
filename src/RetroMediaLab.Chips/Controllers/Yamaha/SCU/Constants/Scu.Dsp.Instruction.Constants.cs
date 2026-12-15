namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const long DspValueMask = 0x0000ffffffffffffL;
    private const long DspUpperMask = 0x0000ffff00000000L;
    private const long DspSignMask = 0x0000800000000000L;
    private const uint DspLowSignMask = 0x80000000;
    private const int DspAluShift = 26;
    private const int DspCarry32Shift = 32;
    private const int DspCarry48Shift = 48;
    private const int DspSign48Shift = 47;
    private const int DspRotateByteShift = 8;
    private const int DspRotateByteCarryShift = 24;
    private const int DspRotateBitShift = 31;
    private const uint DspAluNop = 0;
    private const uint DspAluAnd = 1;
    private const uint DspAluOr = 2;
    private const uint DspAluXor = 3;
    private const uint DspAluAdd = 4;
    private const uint DspAluSubtract = 5;
    private const uint DspAluAdd48 = 6;
    private const uint DspAluShiftRight = 8;
    private const uint DspAluRotateRight = 9;
    private const uint DspAluShiftLeft = 10;
    private const uint DspAluRotateLeft = 11;
    private const uint DspAluRotateByte = 15;
}
