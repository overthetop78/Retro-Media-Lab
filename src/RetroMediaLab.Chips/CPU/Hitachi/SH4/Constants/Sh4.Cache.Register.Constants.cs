namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController
{
    private const int RegisterCount = 18;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const uint PageTableLowWriteMask = 0x1ffffdff;
    private const uint TrapWriteMask = 0x000003fc, EventWriteMask = 0x00000fff, AssistanceWriteMask = 0x0f;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
