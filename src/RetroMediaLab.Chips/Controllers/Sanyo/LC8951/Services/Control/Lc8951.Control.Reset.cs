using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void ClearState()
    {
        cdc.ifstat = default;
        cdc.ifctrl = default;
        cdc.dbc = default;
        cdc.dac = default;
        cdc.pt = default;
        cdc.wa = default;
        cdc.ctrl.AsSpan().Clear();
        cdc.head.AsSpan().Clear();
        cdc.stat.AsSpan().Clear();
        cdc.cycles.AsSpan().Clear();
        cdc.ram.AsSpan().Clear();
        cdc.ar_mask = default;
        cdc.irq = default;
        cdc.dma_w = cdc.halted_dma_w = null;
    }

    private void cdc_reset()
    {
        unchecked
        {
            scd_regs[(int)((4 >> 1))].Low = unchecked((byte)(0));
            cdc.ifstat = unchecked((byte)(255));
            cdc.ifctrl = unchecked((byte)(0));
            cdc.ctrl[(int)(0)] = unchecked((byte)(0));
            cdc.ctrl[(int)(1)] = unchecked((byte)(0));
            cdc.stat[(int)(0)] = unchecked((byte)(0));
            cdc.stat[(int)(1)] = unchecked((byte)(0));
            cdc.stat[(int)(2)] = unchecked((byte)(0));
            cdc.stat[(int)(3)] = unchecked((byte)(128));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(0)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(1)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(2)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(3)] = unchecked((byte)(1));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(0)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(1)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(2)] = unchecked((byte)(0));
            new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(3)] = unchecked((byte)(0));
            cdc.cycles[(int)(0)] = (cdc.cycles[(int)(1)] = 0);
            cdc.dma_w = (cdc.halted_dma_w = null);
            cdc.irq = unchecked((byte)(0));
            if (((unchecked((int)(pending)) & (1 << 5)) != 0))
            {
                pending &= unchecked((byte)((~(1 << 5))));
                s68k_update_irq(unchecked((uint)(((unchecked((int)(pending)) & unchecked((int)(scd_regs[(int)((50 >> 1))].Low))) >> 1))));
            }
        }
    }
}
