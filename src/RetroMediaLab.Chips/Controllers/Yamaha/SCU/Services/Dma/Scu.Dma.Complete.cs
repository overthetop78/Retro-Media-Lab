using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void DmaFinish(ref QueuedDma dma)
    {
        dma = default;
        dma.Status = DmaStatusFinished;
        ScuSortDma();
        if (!ScuActiveDmaExists() && _dmaQueue[0].Status == DmaStatusQueued)
            _dmaQueue[0].Status = DmaStatusActive;
    }

    private void DmaFinished(ref QueuedDma dma)
    {
        if (dma.BusType == DmaTransferAToB)
            _registers.DSTA &= ~0x300000u;
        switch (dma.Level)
        {
            case 0:
                _registers.DSTA &= ~(1u << 4);
                SendLevel0DmaEnd();
                break;
            case 1:
                _registers.DSTA &= ~(1u << 8);
                SendLevel1DmaEnd();
                break;
            case 2:
                _registers.DSTA &= ~(1u << 12);
                SendLevel2DmaEnd();
                break;
        }

        DmaFinish(ref dma);
    }

    private void CheckDmaFinished(ref QueuedDma dma)
    {
        if (dma.Count == 0)
        {
            if (dma.IsIndirect != 0)
            {
                if (dma.IsLastIndirect != 0)
                {
                    dma.Status = DmaStatusFinished;
                    DmaFinished(ref dma);
                }
                else
                {
                    DmaReadIndirect(ref dma);
                    dma.BusType = GetBusType(dma.ReadAddress, dma.WriteAddress);
                    dma.IndirectAddress += 12;
                }
            }
            else
            {
                DmaFinished(ref dma);
            }
        }
    }
}
