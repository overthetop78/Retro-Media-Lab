namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class HollyG2Dma
{
    private const int G2BusClock = 25_000_000;
    private const uint MaximumDmaLength = 0x02000000;
    private const uint TransferLengthMask = 0x01ffffe0;
    private const int ImmediateTransferCycles = 512;
    private const uint ParameterStride = 0x20;
    private const uint DebugStride = 0x10;
    private const uint RootCounterOffset = 4;
    private const uint LengthCounterOffset = 8;
    internal const uint SuspendEnableBit = 4;
    internal const uint SuspendReadMask = 0x30;
    private const uint SuspendTriggerOffset = 0x0c;
}
