using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ScuDmaTickAll(uint cycles)
    {
        for (uint i = 0; i < cycles && _dmaQueue[0].Status == DmaStatusActive; i++)
        {
            ScuDmaTick(ref _dmaQueue[0]);
        }
    }
}
