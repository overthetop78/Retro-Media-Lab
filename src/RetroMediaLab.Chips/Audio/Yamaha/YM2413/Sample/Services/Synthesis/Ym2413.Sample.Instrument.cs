
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void set_mul(int slot, int v)
        {
            unchecked
            {
                ChannelState CH = ym2413.P_CH[(int)((slot / 2))];
                OperatorState SLOT = CH.SLOT[(int)((slot & 1))];
                SLOT.mul = mul_tab[(int)((v & 15))];
                SLOT.KSR = unchecked((byte)((((v & 16) != 0) ? 0 : 2)));
                SLOT.eg_type = unchecked((byte)((v & 32)));
                SLOT.vib = unchecked((byte)((v & 64)));
                SLOT.AMmask = unchecked((uint)((((v & 128) != 0) ? (~0) : 0)));
                CALC_FCSLOT(CH, SLOT);
            }
        }
        private void set_ksl_tl(int chan, int v)
        {
            unchecked
            {
                ChannelState CH = ym2413.P_CH[(int)(chan)];
                OperatorState SLOT = CH.SLOT[0];
                int ksl = (v >> 6);
                SLOT.ksl = unchecked((byte)(((ksl != 0) ? (3 - ksl) : 31)));
                SLOT.TL = unchecked((uint)(((v & 63) << ((10 - 2) - 7))));
                SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
            }
        }
        private void set_ksl_wave_fb(int chan, int v)
        {
            unchecked
            {
                ChannelState CH = ym2413.P_CH[(int)(chan)];
                OperatorState SLOT = CH.SLOT[0];
                SLOT.wavetable = unchecked((uint)((((v & 8) >> 3) * (1 << 10))));
                SLOT.fb_shift = unchecked((byte)((((v & 7) != 0) ? ((v & 7) + 8) : 0)));
                SLOT = CH.SLOT[1];
                SLOT.wavetable = unchecked((uint)((((v & 16) >> 4) * (1 << 10))));
                v >>= 6;
                SLOT.ksl = unchecked((byte)(((v != 0) ? (3 - v) : 31)));
                SLOT.TLL = unchecked((int)((SLOT.TL + (CH.ksl_base >> unchecked((int)(SLOT.ksl))))));
            }
        }
        private void set_ar_dr(int slot, int v)
        {
            unchecked
            {
                ChannelState CH = ym2413.P_CH[(int)((slot / 2))];
                OperatorState SLOT = CH.SLOT[(int)((slot & 1))];
                SLOT.ar = unchecked((uint)((((v >> 4) != 0) ? (16 + ((v >> 4) << 2)) : 0)));
                if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) >= unchecked((uint)((16 + 60)))))
                {
                    SLOT.eg_sh_ar = 13;
                    SLOT.eg_sel_ar = unchecked((ushort)((0 * 16)));
                }
                else if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) >= unchecked((uint)((16 + 48)))))
                {
                    SLOT.eg_sh_ar = 0;
                    SLOT.eg_sel_ar = unchecked((ushort)((unchecked((int)(eg_rate_select[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))])) + (4 * 16))));
                }
                else
                {
                    SLOT.eg_sh_ar = eg_rate_shift[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
                    SLOT.eg_sel_ar = unchecked((ushort)(eg_rate_select[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))]));
                }
                SLOT.dr = unchecked((uint)((((v & 15) != 0) ? (16 + ((v & 15) << 2)) : 0)));
                SLOT.eg_sh_dr = eg_rate_shift[(int)((SLOT.dr + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_dr = eg_rate_select[(int)((SLOT.dr + unchecked((uint)(SLOT.ksr))))];
            }
        }
        private void set_sl_rr(int slot, int v)
        {
            unchecked
            {
                ChannelState CH = ym2413.P_CH[(int)((slot / 2))];
                OperatorState SLOT = CH.SLOT[(int)((slot & 1))];
                SLOT.sl = sl_tab[(int)((v >> 4))];
                SLOT.rr = unchecked((uint)((((v & 15) != 0) ? (16 + ((v & 15) << 2)) : 0)));
                SLOT.eg_sh_rr = eg_rate_shift[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_rr = eg_rate_select[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
            }
        }
        private void load_instrument(uint chan, uint slot, ReadOnlySpan<byte> inst)
        {
            unchecked
            {
                set_mul(unchecked((int)(slot)), unchecked((int)(inst[0])));
                set_mul(unchecked((int)((slot + 1u))), unchecked((int)(inst[1])));
                set_ksl_tl(unchecked((int)(chan)), unchecked((int)(inst[2])));
                set_ksl_wave_fb(unchecked((int)(chan)), unchecked((int)(inst[3])));
                set_ar_dr(unchecked((int)(slot)), unchecked((int)(inst[4])));
                set_ar_dr(unchecked((int)((slot + 1u))), unchecked((int)(inst[5])));
                set_sl_rr(unchecked((int)(slot)), unchecked((int)(inst[6])));
                set_sl_rr(unchecked((int)((slot + 1u))), unchecked((int)(inst[7])));
            }
        }
        private void update_instrument_zero(byte r)
        {
            unchecked
            {
                ReadOnlySpan<byte> inst = (ym2413.inst_tab.AsSpan(0 * 8));
                uint chan = default;
                uint chan_max = 9u;
                if (((unchecked((int)(ym2413.rhythm)) & 32) != 0)) chan_max = 6u;
                switch ((unchecked((int)(r)) & 7))
                {
                    case 0:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_mul(unchecked((int)((chan * 2u))), unchecked((int)(inst[0])));
                            }
                        }
                        break;
                    case 1:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_mul(unchecked((int)(((chan * 2u) + 1u))), unchecked((int)(inst[1])));
                            }
                        }
                        break;
                    case 2:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_ksl_tl(unchecked((int)(chan)), unchecked((int)(inst[2])));
                            }
                        }
                        break;
                    case 3:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_ksl_wave_fb(unchecked((int)(chan)), unchecked((int)(inst[3])));
                            }
                        }
                        break;
                    case 4:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_ar_dr(unchecked((int)((chan * 2u))), unchecked((int)(inst[4])));
                            }
                        }
                        break;
                    case 5:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_ar_dr(unchecked((int)(((chan * 2u) + 1u))), unchecked((int)(inst[5])));
                            }
                        }
                        break;
                    case 6:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_sl_rr(unchecked((int)((chan * 2u))), unchecked((int)(inst[6])));
                            }
                        }
                        break;
                    case 7:
                        for (chan = 0u; (chan < chan_max); chan++)
                        {
                            if (((unchecked((int)(ym2413.instvol_r[(int)(chan)])) & 240) == 0))
                            {
                                set_sl_rr(unchecked((int)(((chan * 2u) + 1u))), unchecked((int)(inst[7])));
                            }
                        }
                        break;
                }
            }
        }
    }
}
