namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4SerialCommunicationRegisters
{
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
    private const int RegisterCount = 8;
    private const uint StatusWriteMask = 0xf9, PortWriteMask = 0x8f;
    private const uint StatusReset = 0x84;
}
