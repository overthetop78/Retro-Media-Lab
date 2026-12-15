using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ScuDmaSortActivate(ref QueuedDma dma)
    {
        ScuSortDma();
        ref QueuedDma next = ref _dmaQueue[0];
        if (ScuActiveDmaExists() || next.Status != DmaStatusQueued)
            return;
        next.Status = DmaStatusActive;
        if (next.Level <= 2)
            _registers.DSTA |= 0x10u << (next.Level * 4);
        if (dma.BusType == DmaTransferAToB)
            _registers.DSTA |= 0x300000;
    }
}
