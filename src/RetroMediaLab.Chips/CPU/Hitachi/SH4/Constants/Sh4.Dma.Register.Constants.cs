namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4DmaRegisters
{
    private const int BurstBytes = 32;
    private const uint TransferEnd = 2;
    private const uint OperationAddress = 0xFFA00040;
    private const int RegisterCount = 17;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const uint CountWriteMask = 0x00ffffff, OperationWriteMask = 0x00008307;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
