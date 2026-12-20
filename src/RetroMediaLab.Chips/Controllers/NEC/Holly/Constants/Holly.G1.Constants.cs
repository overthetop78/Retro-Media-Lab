namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed unsafe partial class HollyG1Port
{
    private const int FastLoadCycles = 512;
    private const uint MaximumDmaLength = 0x02000000;
    private const uint DmaBlockSize = 10240;
    private const uint LegacyMediaBytesPerSecond = 1_800_000;
    private const uint LegacyBufferBytesPerSecond = 25_000_000;
    private const uint DmaAlignmentMask = 0x1f;
    private const uint DmaCounterMask = 0x01ffffe0;
    private const int DmaBurstBytes = 32;
    private const uint DmaOperationAddress = 0xffa00040;
    private const uint DmaOperationMask = 0xffff8201;
    private const uint DmaOperationValue = 0x8201;
}
