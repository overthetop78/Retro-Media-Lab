
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void OPLLWriteReg(int r, int v)
        {
            unchecked
            {
                ChannelState CH = default;
                OperatorState SLOT = default;
                r &= 255;
                v &= 255;
                switch ((r & 240))
                {
                    case 0:
                        {
                            switch ((r & 15))
                            {
                                case 0:
                                case 1:
                                case 2:
                                case 3:
                                case 4:
                                case 5:
                                case 6:
                                case 7:
                                    {
                                        ym2413.inst_tab[(0 * 8) + ((int)(r))] = unchecked((byte)(v));
                                        update_instrument_zero(unchecked((byte)(r)));
                                        break;
                                    }
                                case 14:
                                    {
                                        if (((v & 32) != 0))
                                        {
                                            if (((unchecked((int)(ym2413.rhythm)) & 32) == 0))
                                            {
                                                load_instrument(6u, 12u, (ym2413.inst_tab.AsSpan(16 * 8)));
                                                load_instrument(7u, 14u, (ym2413.inst_tab.AsSpan(17 * 8)));
                                                CH = ym2413.P_CH[7];
                                                SLOT = CH.SLOT[0];
                                                SLOT.TL = unchecked((uint)((((unchecked((int)(ym2413.instvol_r[7])) >> 4) << 2) << ((10 - 2) - 7))));
                                                SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
                                                load_instrument(8u, 16u, (ym2413.inst_tab.AsSpan(18 * 8)));
                                                CH = ym2413.P_CH[8];
                                                SLOT = CH.SLOT[0];
                                                SLOT.TL = unchecked((uint)((((unchecked((int)(ym2413.instvol_r[8])) >> 4) << 2) << ((10 - 2) - 7))));
                                                SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
                                            }
                                            if (((v & 16) != 0))
                                            {
                                                KEY_ON(ym2413.P_CH[6].SLOT[0], 2u);
                                                KEY_ON(ym2413.P_CH[6].SLOT[1], 2u);
                                            }
                                            else
                                            {
                                                KEY_OFF(ym2413.P_CH[6].SLOT[0], unchecked((uint)((~2))));
                                                KEY_OFF(ym2413.P_CH[6].SLOT[1], unchecked((uint)((~2))));
                                            }
                                            if (((v & 1) != 0)) KEY_ON(ym2413.P_CH[7].SLOT[0], 2u); else KEY_OFF(ym2413.P_CH[7].SLOT[0], unchecked((uint)((~2))));
                                            if (((v & 8) != 0)) KEY_ON(ym2413.P_CH[7].SLOT[1], 2u); else KEY_OFF(ym2413.P_CH[7].SLOT[1], unchecked((uint)((~2))));
                                            if (((v & 4) != 0)) KEY_ON(ym2413.P_CH[8].SLOT[0], 2u); else KEY_OFF(ym2413.P_CH[8].SLOT[0], unchecked((uint)((~2))));
                                            if (((v & 2) != 0)) KEY_ON(ym2413.P_CH[8].SLOT[1], 2u); else KEY_OFF(ym2413.P_CH[8].SLOT[1], unchecked((uint)((~2))));
                                        }
                                        else
                                        {
                                            if (((unchecked((int)(ym2413.rhythm)) & 32) != 0))
                                            {
                                                load_instrument(6u, 12u, (ym2413.inst_tab.AsSpan((int)((unchecked((int)(ym2413.instvol_r[6])) >> 4)) * 8)));
                                                load_instrument(7u, 14u, (ym2413.inst_tab.AsSpan((int)((unchecked((int)(ym2413.instvol_r[7])) >> 4)) * 8)));
                                                load_instrument(8u, 16u, (ym2413.inst_tab.AsSpan((int)((unchecked((int)(ym2413.instvol_r[8])) >> 4)) * 8)));
                                            }
                                            KEY_OFF(ym2413.P_CH[6].SLOT[0], unchecked((uint)((~2))));
                                            KEY_OFF(ym2413.P_CH[6].SLOT[1], unchecked((uint)((~2))));
                                            KEY_OFF(ym2413.P_CH[7].SLOT[0], unchecked((uint)((~2))));
                                            KEY_OFF(ym2413.P_CH[7].SLOT[1], unchecked((uint)((~2))));
                                            KEY_OFF(ym2413.P_CH[8].SLOT[0], unchecked((uint)((~2))));
                                            KEY_OFF(ym2413.P_CH[8].SLOT[1], unchecked((uint)((~2))));
                                        }
                                        ym2413.rhythm = unchecked((byte)((v & 63)));
                                        break;
                                    }
                            }
                            break;
                        }
                    case 16:
                    case 32:
                        {
                            int block_fnum = default;
                            int chan = (r & 15);
                            if ((chan >= 9)) chan -= 9;
                            CH = ym2413.P_CH[(int)(chan)];
                            if (((r & 16) != 0))
                            {
                                block_fnum = unchecked((int)(((CH.block_fnum & 3840u) | unchecked((uint)(v)))));
                            }
                            else
                            {
                                block_fnum = unchecked((int)((unchecked((uint)(((v & 15) << 8))) | (CH.block_fnum & 255u))));
                                if (((v & 16) != 0))
                                {
                                    KEY_ON(CH.SLOT[0], 1u);
                                    KEY_ON(CH.SLOT[1], 1u);
                                }
                                else
                                {
                                    KEY_OFF(CH.SLOT[0], unchecked((uint)((~1))));
                                    KEY_OFF(CH.SLOT[1], unchecked((uint)((~1))));
                                }
                                CH.sus = unchecked((byte)((v & 32)));
                            }
                            if ((CH.block_fnum != unchecked((uint)(block_fnum))))
                            {
                                byte block = default;
                                CH.block_fnum = unchecked((uint)(block_fnum));
                                CH.kcode = unchecked((byte)(((block_fnum & 3840) >> 8)));
                                CH.ksl_base = ksl_tab[(int)((block_fnum >> 5))];
                                block_fnum = (block_fnum * 2);
                                block = unchecked((byte)(((block_fnum & 7168) >> 10)));
                                CH.fc = (((uint)(block_fnum & 1023) << 12) >> (7 - unchecked((int)(block))));
                                CH.SLOT[0].TLL = unchecked((int)((CH.SLOT[0].TL + (CH.ksl_base >> unchecked((int)(CH.SLOT[0].ksl))))));
                                CH.SLOT[1].TLL = unchecked((int)((CH.SLOT[1].TL + (CH.ksl_base >> unchecked((int)(CH.SLOT[1].ksl))))));
                                CALC_FCSLOT(CH, CH.SLOT[0]);
                                CALC_FCSLOT(CH, CH.SLOT[1]);
                            }
                            break;
                        }
                    case 48:
                        {
                            int chan = (r & 15);
                            if ((chan >= 9)) chan -= 9;
                            CH = ym2413.P_CH[(int)(chan)];
                            SLOT = CH.SLOT[1];
                            SLOT.TL = unchecked((uint)((((v & 15) << 2) << ((10 - 2) - 7))));
                            SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
                            if (((chan >= 6) && ((unchecked((int)(ym2413.rhythm)) & 32) != 0)))
                            {
                                if ((chan >= 7))
                                {
                                    SLOT = CH.SLOT[0];
                                    SLOT.TL = unchecked((uint)((((v >> 4) << 2) << ((10 - 2) - 7))));
                                    SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
                                }
                            }
                            else
                            {
                                if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) != (v & 240)))
                                {
                                    ym2413.instvol_r[(int)(chan)] = unchecked((byte)(v));
                                    load_instrument(unchecked((uint)(chan)), unchecked((uint)((chan * 2))), (ym2413.inst_tab.AsSpan((int)((v >> 4)) * 8)));
                                }
                            }
                            break;
                        }
                    default:
                        break;
                }
            }
        }
        private void YM2413Write(uint a, uint v)
        {
            if ((a & 1u) == 0)
                ym2413.address = (byte)v;
            else
                OPLLWriteReg(ym2413.address, (byte)v);
        }

    }
}
