using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void cdc_reg_w(byte data)
    {
        unchecked
        {
            switch (scd_regs[(int)((4 >> 1))].Low)
            {
                case 1:
                {
                    byte prev_irq = cdc.irq;
                    if ((sub_cycles > cdc.cycles[(int)(1)]))
                    {
                        cdc.ifstat |= unchecked((byte)(32));
                        prev_irq &= unchecked((byte)((~32)));
                    }

                    cdc.irq = unchecked((byte)((((~unchecked((int)(cdc.ifstat))) & unchecked((int)(data))) & (64 | 32))));
                    if ((((cdc.irq != 0) && (!(prev_irq != 0))) && ((unchecked((int)(scd_regs[(int)((50 >> 1))].Low)) & 32) != 0)))
                    {
                        pending |= unchecked((byte)((1 << 5)));
                        s68k_update_irq(unchecked((uint)(((unchecked((int)(pending)) & unchecked((int)(scd_regs[(int)((50 >> 1))].Low))) >> 1))));
                    }

                    if ((!((unchecked((int)(data)) & 2) != 0)))
                    {
                        cdc.ifstat |= unchecked((byte)((8 | 2)));
                        cdc.dma_w = (cdc.halted_dma_w = null);
                    }

                    cdc.ifctrl = data;
                    break;
                }

                case 2:
                    cdc.dbc.Low = data;
                    break;
                case 3:
                    cdc.dbc.High = unchecked((byte)((unchecked((int)(data)) & 15)));
                    break;
                case 4:
                    cdc.dac.Low = data;
                    break;
                case 5:
                    cdc.dac.High = data;
                    break;
                case 6:
                {
                    if (((unchecked((int)(cdc.ifctrl)) & 2) != 0))
                    {
                        cdc.ifstat &= unchecked((byte)((~(8 | 2))));
                        scd_regs[(int)((4 >> 1))].High &= unchecked((byte)(7));
                        cdc_dma_init();
                        cdc.cycles[(int)(0)] = sub_cycles;
                    }

                    break;
                }

                case 7:
                {
                    cdc.ifstat |= unchecked((byte)(64));
                    cdc.irq &= unchecked((byte)((~64)));
                    break;
                }

                case 8:
                    cdc.wa.Low = data;
                    break;
                case 9:
                    cdc.wa.High = data;
                    break;
                case 10:
                {
                    cdc.stat[(int)(0)] = unchecked((byte)((unchecked((int)(data)) & 128)));
                    if ((!((unchecked((int)(data)) & 128) != 0)))
                    {
                        cdc.ifstat |= unchecked((byte)(32));
                        cdc.irq &= unchecked((byte)((~32)));
                    }

                    if (((unchecked((int)(data)) & 16) != 0))
                    {
                        cdc.stat[(int)(2)] = unchecked((byte)(((unchecked((int)(cdc.ctrl[(int)(1)])) & 8) | ((unchecked((int)(new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(2)])) & 32) >> 3))));
                    }
                    else
                    {
                        cdc.stat[(int)(2)] = unchecked((byte)((unchecked((int)(cdc.ctrl[(int)(1)])) & (8 | 4))));
                    }

                    cdc.ctrl[(int)(0)] = data;
                    break;
                }

                case 11:
                {
                    if (((unchecked((int)(cdc.ctrl[(int)(0)])) & 16) != 0))
                    {
                        cdc.stat[(int)(2)] = unchecked((byte)(((unchecked((int)(data)) & 8) | ((unchecked((int)(new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(2)])) & 32) >> 3))));
                    }
                    else
                    {
                        cdc.stat[(int)(2)] = unchecked((byte)((unchecked((int)(data)) & (8 | 4))));
                    }

                    cdc.ctrl[(int)(1)] = data;
                    break;
                }

                case 12:
                    cdc.pt.Low = data;
                    break;
                case 13:
                    cdc.pt.High = data;
                    break;
                case 15:
                    cdc_reset();
                    break;
                default:
                    break;
            }

            if ((scd_regs[(int)((4 >> 1))].Low != 0))
            {
                scd_regs[(int)((4 >> 1))].Low = unchecked((byte)(((unchecked((int)(scd_regs[(int)((4 >> 1))].Low)) + 1) & unchecked((int)(cdc.ar_mask)))));
            }
        }
    }
}
