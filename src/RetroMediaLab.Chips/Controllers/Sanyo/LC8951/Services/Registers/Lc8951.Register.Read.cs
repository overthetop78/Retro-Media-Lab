using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private byte cdc_reg_r()
    {
        unchecked
        {
            byte data = default;
            switch (scd_regs[(int)((4 >> 1))].Low)
            {
                case 1:
                {
                    if ((sub_cycles > cdc.cycles[(int)(1)]))
                    {
                        cdc.ifstat |= unchecked((byte)(32));
                        cdc.irq &= unchecked((byte)((~32)));
                    }

                    data = cdc.ifstat;
                    break;
                }

                case 2:
                {
                    data = cdc.dbc.Low;
                    break;
                }

                case 3:
                {
                    data = cdc.dbc.High;
                    break;
                }

                case 4:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[(int)(1)])) & 1)) * 4)[(int)(0)];
                    break;
                }

                case 5:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[(int)(1)])) & 1)) * 4)[(int)(1)];
                    break;
                }

                case 6:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[(int)(1)])) & 1)) * 4)[(int)(2)];
                    break;
                }

                case 7:
                {
                    data = new ArrayPointer<byte>(cdc.head, (int)((unchecked((int)(cdc.ctrl[(int)(1)])) & 1)) * 4)[(int)(3)];
                    break;
                }

                case 8:
                {
                    data = cdc.pt.Low;
                    break;
                }

                case 9:
                {
                    data = cdc.pt.High;
                    break;
                }

                case 10:
                {
                    data = cdc.wa.Low;
                    break;
                }

                case 11:
                {
                    data = cdc.wa.High;
                    break;
                }

                case 12:
                {
                    data = cdc.stat[(int)(0)];
                    break;
                }

                case 13:
                {
                    data = unchecked((byte)(0));
                    break;
                }

                case 14:
                {
                    data = cdc.stat[(int)(2)];
                    break;
                }

                case 15:
                {
                    data = cdc.stat[(int)(3)];
                    cdc.stat[(int)(3)] = unchecked((byte)(128));
                    cdc.ifstat |= unchecked((byte)(32));
                    cdc.irq &= unchecked((byte)((~32)));
                    break;
                }

                default:
                {
                    data = unchecked((byte)(255));
                    break;
                }
            }

            if ((scd_regs[(int)((4 >> 1))].Low != 0))
            {
                scd_regs[(int)((4 >> 1))].Low = unchecked((byte)(((unchecked((int)(scd_regs[(int)((4 >> 1))].Low)) + 1) & unchecked((int)(cdc.ar_mask)))));
            }

            return data;
        }
    }
}
