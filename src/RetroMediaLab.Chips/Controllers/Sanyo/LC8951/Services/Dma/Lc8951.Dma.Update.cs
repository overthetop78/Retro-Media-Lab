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
                cycles - (uint)cdc.cycles[0]);

            if (elapsed <= 0)
                return;

            int dmaBytes = (int)(
                (((long)elapsed + 15) / 16) & ~7L);

            if (dmaBytes == 0)
                return;

            int remaining = cdc.dbc.Word + 1;

            if (dmaBytes < remaining)
            {
                writeDma((uint)dmaBytes);

                cdc.dbc.Word -= (ushort)dmaBytes;
                cdc.cycles[0] += dmaBytes * 16;

                return;
            }

            writeDma((uint)remaining);

            cdc.cycles[0] += remaining * 16;

            cdc.dbc.Word = 0xFFFF;

            cdc.ifstat |= 0x0A;
            cdc.ifstat &= 0xBF;

            if ((cdc.ifctrl & 0x40) != 0)
            {
                if ((cdc.irq & 0x20) != 0 &&
                    cdc.cycles[0] > cdc.cycles[1])
                {
                    cdc.ifstat |= 0x20;
                    cdc.irq &= 0xDF;
                }

                if (cdc.irq == 0 &&
                    (scd_regs[0x32 >> 1].Low & 0x20) != 0)
                {
                    pending |= 1 << 5;

                    s68k_update_irq((uint)(
                        (pending & scd_regs[0x32 >> 1].Low) >> 1));
                }

                cdc.irq |= 0x40;
            }

            scd_regs[0x04 >> 1].High = (byte)(
                (scd_regs[0x04 >> 1].High & 7) | 0x80);

            if ((sub_stopped & 0x10) != 0)
            {
                if (sub_cycles < cdc.cycles[0])
                    sub_cycles = cdc.cycles[0];

                sub_stopped = 0;
            }

            cdc.dma_w = null;
            cdc.halted_dma_w = null;
        }
    }
}
