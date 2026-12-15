using System;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private void CheckDspDmaFinished(ref QueuedDma dma)
    {
        if (dma.Count != 0)
            return;
        _registers.DSTA &= ~1u;
        _registers.DSTA &= ~0x700000u;
        _dsp.ProgControlPort.T0 = 0;
        DmaFinish(ref dma);
    }
}
