using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ScuDmaTick(ref QueuedDma dma)
    {
        if (dma.IsDsp != 0)
            ScuDmaTickDsp(ref dma);
        else if (dma.BusType == DmaTransferCpuToB || dma.BusType == DmaTransferAToB)
            ScuDmaTickToB(ref dma);
        else if (dma.BusType == DmaTransferAToCpu || dma.BusType == DmaTransferCpuToA)
            ScuDmaTickAToCpu(ref dma);
        else if (dma.BusType == DmaTransferBToCpu || dma.BusType == DmaTransferBToA)
            ScuDmaTickFromB(ref dma);
        else
            ScuDmaTick32(ref dma);
    }
}
