namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private void cdc_dma_init(bool restarted = false)
    {
        if ((cdc.ifstat & 2) != 0) return;
        cdc.dma_w = cdc.halted_dma_w = null;
        _bus.StartTransfer(restarted);
    }
}
