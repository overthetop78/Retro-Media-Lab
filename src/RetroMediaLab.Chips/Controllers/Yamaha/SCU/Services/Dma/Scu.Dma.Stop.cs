namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void StopMainDma()
    {
        for (int i = 0; i < _dmaQueue.Length; i++)
            if (_dmaQueue[i].IsDsp == 0)
                _dmaQueue[i] = default;
        ScuSortDma();
        _registers.DSTA &= ~MainDmaActiveStatusMask;
        if (_dmaQueue[0].IsDsp == 0)
            _registers.DSTA &= ~DmaABusStatusMask;
        else if (_dmaQueue[0].Status == DmaStatusQueued)
            _dmaQueue[0].Status = DmaStatusActive;
    }
}
