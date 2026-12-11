
namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyPvrDma
{
    private const int BurstBytes = 32;
    private const uint MaximumTransferLength = 0x01000000;
    private const int DmaOperationIndex = 16;
    private const int Channel2SourceIndex = 8;
    private const int Channel2CountIndex = 10;
    private const int Channel2ControlIndex = 11;
    private const int Channel0SourceIndex = 0;
    private const int Channel0CountIndex = 2;
    private const int Channel0ControlIndex = 3;
    private const uint TransferEnd = 2;
    private const uint AddressError = 4;
    private const uint OperationMask = 0xFFFF8201;
    // Sega System Architecture (1999-09-03), p.22: TA burst writes peak at 640 MB/s.
    // This is the uncontended minimum per 32-byte packet, not an exact bus model:
    // FIFO waits and C2DPRYC/C2DMAXL arbitration (p.291) are not represented here.
    private int BurstWriteCycles;
}
