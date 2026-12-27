namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4SerialFifoRegisters
{
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
    private const int RegisterCount = 10;
    private const uint LineStatusWriteMask = 1;
    private const uint StatusReset = 0x60;
}
