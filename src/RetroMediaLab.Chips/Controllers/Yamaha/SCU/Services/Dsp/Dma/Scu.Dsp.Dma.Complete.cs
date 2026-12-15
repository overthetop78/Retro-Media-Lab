using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void CheckDspDmaFinished(ref QueuedDma dma)
    {
        if (dma.Count != 0)
            return;
        _registers.DSTA &= ~1u;
        _registers.DSTA &= ~0x700000u;
        _dspHardware.ProgControlPort.T0 = 0;
        DmaFinish(ref dma);
    }
}
