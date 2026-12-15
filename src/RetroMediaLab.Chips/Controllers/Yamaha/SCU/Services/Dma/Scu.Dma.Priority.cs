using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void SwapDmaQueue(int i, int j)
    {
        QueuedDma temp = _dmaQueue[i];
        _dmaQueue[i] = _dmaQueue[j];
        _dmaQueue[j] = temp;
    }

    private void ScuSortDma()
    {
        int i = 0;
        for (i = 0; i < 16; i++)
        {
            int j = 0;
            for (j = 0; j < 16; j++)
            {
                if (_dmaQueue[i].Status > _dmaQueue[j].Status)
                {
                    SwapDmaQueue(i, j);
                }
            }
        }
    }
}
