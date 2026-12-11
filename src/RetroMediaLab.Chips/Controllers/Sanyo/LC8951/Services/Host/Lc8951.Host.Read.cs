using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private ushort cdc_host_r(byte cpu_access)
    {
        unchecked
        {
            ushort data = scd_regs[(int)((8 >> 1))].Word;
            if (((unchecked((int)(scd_regs[(int)((4 >> 1))].High)) & 71) == unchecked((int)(cpu_access))))
            {
                if (((unchecked((int)(scd_regs[(int)((4 >> 1))].High)) & 128) != 0))
                {
                    scd_regs[(int)((4 >> 1))].High &= unchecked((byte)((~64)));
                }
                else
                {
                    scd_regs[(int)((8 >> 1))].Word = unchecked((ushort)(((unchecked((int)(cdc.ram[(int)((unchecked((int)(cdc.dac.Word)) & 16382))])) << 8) | unchecked((int)(cdc.ram[(int)(((unchecked((int)(cdc.dac.Word)) & 16382) + 1))])))));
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
                }
            }

            return data;
        }
    }
}
