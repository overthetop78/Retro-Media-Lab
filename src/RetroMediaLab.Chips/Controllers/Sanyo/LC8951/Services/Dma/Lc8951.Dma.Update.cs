namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private void cdc_dma_update(uint cycles)
    {
        if (cdc.dma_w is not { } writeDma)
            return;

        unchecked
        {
            int elapsed = (int)(
                cycles - (uint)cdc.cycles[DmaCycleIndex]);

            if (elapsed <= 0)
                return;

            int dmaBytes = (int)(
                ((unchecked((uint)elapsed) + DmaCycleRounding) >> DmaCycleShift)
                & DmaBurstMask);

            if (dmaBytes == 0)
                return;

            int remaining = cdc.dbc.Word + 1;

            if (dmaBytes < remaining)
            {
                writeDma((uint)dmaBytes);

                cdc.dbc.Word -= (ushort)dmaBytes;
                cdc.cycles[DmaCycleIndex] += dmaBytes * (1 << DmaCycleShift);

                return;
            }

            writeDma((uint)remaining);

            cdc.cycles[DmaCycleIndex] += remaining * (1 << DmaCycleShift);

            cdc.dbc.Word = ExhaustedByteCount;

            CompleteDataTransfer();
            _bus.CompleteTransfer(cdc.cycles[DmaCycleIndex], true);

            cdc.dma_w = null;
            cdc.halted_dma_w = null;
        }
    }
}
