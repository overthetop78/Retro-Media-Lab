using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ScuDmaTick32(ref QueuedDma dma)
    {
        uint srcValue = 0;
        if (_bus.CheckWait(dma.ReadAddress, 2))
            return;
        srcValue = _bus.ReadLong(dma.ReadAddress);
        _bus.WriteLong(dma.WriteAddress, srcValue);
        dma.ReadAddress += dma.ReadAdd;
        dma.WriteAddress += dma.WriteAdd;
        dma.Count = unchecked(dma.Count - 4);
        CheckDmaFinished(ref dma);
    }
}
