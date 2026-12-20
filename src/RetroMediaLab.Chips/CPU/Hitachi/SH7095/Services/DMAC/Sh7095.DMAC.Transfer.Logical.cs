using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private uint LogicalDmaSourceAddress => unchecked(_dmaTransaction.Source
        + (_dmaTransaction.Size == 16 ? (uint)_dmaTransaction.WordsRead * 4 : 0)) & Sh7095Constants.PhysicalAddressMask;

    private ulong LogicalDmaDeadline(bool write)
    {
        uint address = write ? _dmaTransaction.Destination & Sh7095Constants.PhysicalAddressMask : LogicalDmaSourceAddress;
        int waits = _external.WaitStates(address, write);
        if (waits < 0) throw new InvalidOperationException("A logical DMA access cannot have negative wait states.");
        // ISh2Bus expresses additional waits in SH-2 clocks, not physical bus widths.
        return Ticks + 1 + (uint)waits;
    }

    private uint ReadLogicalDmaData() => _dmaTransaction.Size switch
    {
        1 => _external.ReadDma8(LogicalDmaSourceAddress),
        2 => _external.ReadDma16(LogicalDmaSourceAddress),
        _ => _external.ReadDma32(LogicalDmaSourceAddress)
    };

    private void WriteLogicalDmaData()
    {
        uint address = _dmaTransaction.Destination & Sh7095Constants.PhysicalAddressMask, data = DmaBufferedWord(_dmaTransaction.WordsWritten);
        switch (_dmaTransaction.Size)
        {
            case 1: _external.Write8(address, (byte)data); break;
            case 2: _external.Write16(address, (ushort)data); break;
            default: _external.Write32(address, data); break;
        }
    }
}
