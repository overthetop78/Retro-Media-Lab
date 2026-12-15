using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void DmaReadIndirect(ref QueuedDma dma)
    {
        uint source = _bus.ReadLong(dma.IndirectAddress + 8);
        dma.OriginalCount = dma.Count = _bus.ReadLong(dma.IndirectAddress);
        dma.WriteAddress = _bus.ReadLong(dma.IndirectAddress + 4);
        dma.ReadAddress = source & 0x7FFFFFFF;
        dma.SecondWord = 0;
        if ((source & 0x80000000) != 0)
            dma.IsLastIndirect = 1;
    }
}
