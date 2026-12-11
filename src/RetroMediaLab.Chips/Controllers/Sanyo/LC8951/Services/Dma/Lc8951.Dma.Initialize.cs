using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void cdc_dma_init()
    {
        unchecked
        {
            if (((unchecked((int)(cdc.ifstat)) & 2) != 0))
                return;
            cdc.dma_w = (cdc.halted_dma_w = null);
            switch ((unchecked((int)(scd_regs[(int)((4 >> 1))].High)) & 7))
            {
                case 2:
                case 3:
                {
                    scd_regs[(int)((8 >> 1))].Word = unchecked((ushort)(((unchecked((int)(cdc.ram[(int)((unchecked((int)(cdc.dac.Word)) & 16382))])) << 8) | unchecked((int)(cdc.ram[(int)(((unchecked((int)(cdc.dac.Word)) & 16382) + 1))])))));
                    scd_regs[(int)((4 >> 1))].High |= unchecked((byte)(64));
                    cdc.dac.Word += unchecked((ushort)(2));
                    cdc.dbc.Word -= unchecked((ushort)(2));
                    if ((unchecked((int)(unchecked((short)(cdc.dbc.Word)))) < 0))
                    {
                        cdc.dbc.Word = unchecked((ushort)(65535));
                        cdc.ifstat |= unchecked((byte)((8 | 2)));
                        cdc.ifstat &= unchecked((byte)((~64)));
                        if (((unchecked((int)(cdc.ifctrl)) & 64) != 0))
                        {
                            if ((((unchecked((int)(cdc.irq)) & 32) != 0) && (cdc.cycles[(int)(0)] > cdc.cycles[(int)(1)])))
                            {
                                cdc.ifstat |= unchecked((byte)(32));
                                cdc.irq &= unchecked((byte)((~32)));
                            }

                            if (((!(cdc.irq != 0)) && ((unchecked((int)(scd_regs[(int)((50 >> 1))].Low)) & 32) != 0)))
                            {
                                pending |= unchecked((byte)((1 << 5)));
                                s68k_update_irq(unchecked((uint)(((unchecked((int)(pending)) & unchecked((int)(scd_regs[(int)((50 >> 1))].Low))) >> 1))));
                            }

                            cdc.irq |= unchecked((byte)(64));
                        }

                        scd_regs[(int)((4 >> 1))].High |= unchecked((byte)(128));
                    }

                    break;
                }

                case 4:
                {
                    cdc.dma_w = pcm_ram_dma_w;
                    break;
                }

                case 5:
                {
                    if (((unchecked((int)(scd_regs[(int)(0)].Low)) & 2) != 0))
                    {
                        cdc.halted_dma_w = prg_ram_dma_w;
                    }
                    else
                    {
                        cdc.dma_w = prg_ram_dma_w;
                    }

                    break;
                }

                case 7:
                {
                    if (((unchecked((int)(scd_regs[(int)((2 >> 1))].Low)) & 4) != 0))
                    {
                        if (((unchecked((int)(scd_regs[(int)((2 >> 1))].Low)) & 1) != 0))
                        {
                            cdc.dma_w = word_ram_0_dma_w;
                        }
                        else
                        {
                            cdc.dma_w = word_ram_1_dma_w;
                        }
                    }
                    else
                    {
                        if (((unchecked((int)(scd_regs[(int)((2 >> 1))].Low)) & 1) != 0))
                        {
                            cdc.halted_dma_w = word_ram_2M_dma_w;
                        }
                        else
                        {
                            cdc.dma_w = word_ram_2M_dma_w;
                        }
                    }

                    break;
                }

                default:
                {
                    break;
                }
            }
        }
    }
}
