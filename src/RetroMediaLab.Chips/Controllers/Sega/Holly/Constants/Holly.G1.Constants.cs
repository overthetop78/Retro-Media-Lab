namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal static partial class HollyG1Port
{
    private const int FastLoadCycles = 512;
    private const uint MaximumDmaLength = 0x02000000;
    private const uint DmaBlockSize = 10240;
    private const uint LegacyMediaBytesPerSecond = 1_800_000;
    private const uint LegacyBufferBytesPerSecond = 25_000_000;
    private const uint DmaAlignmentMask = 0x1f;
    private const uint DmaCounterMask = 0x01ffffe0;
    private const uint DmaOperationAddress = 0xffa00040;
    private const uint DmaOperationMask = 0xffff8201;
    private const uint DmaOperationValue = 0x8201;
    private const string InvalidLength = "\n!\tGDROM: SB_GDLEN has invalid size !\n";
    private const string InvalidOperation = "GDROM: DMAOR has invalid settings ({0:X})";
    private const string EmptyTransfer = "GDROM: Len: {0:X}, Abnormal Termination !";
    private const string ReverseTransfer = "GDROM: SB_GDDIR {0:X} (TO AICA WAVE MEM?)";
    private const string StartTransfer = "GDROM-DMA start addr {0:X8} len {1} fad {2:x}";
    private const string AbortedTransfer = "GD-DMA aborted";
}
