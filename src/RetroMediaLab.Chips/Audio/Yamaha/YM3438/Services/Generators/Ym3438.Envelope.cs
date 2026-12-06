
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_EnvelopeADSR(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + unchecked((uint)(22))) % unchecked((uint)(24)));
            byte nkon = chip.eg_kon_latch[(int)(slot)];
            byte okon = chip.eg_kon[(int)(slot)];
            byte kon_event = default;
            byte koff_event = default;
            byte eg_off = default;
            short level = default;
            short nextlevel = unchecked((short)(0));
            short ssg_level = default;
            byte nextstate = chip.eg_state[(int)(slot)];
            short inc = unchecked((short)(0));
            chip.eg_read[(int)(0)] = unchecked((uint)(chip.eg_read_inc));
            chip.eg_read_inc = ((unchecked((int)(chip.eg_inc)) > 0) ? (byte)1 : (byte)0);
            chip.pg_reset[(int)(slot)] = ((((nkon != 0) && (!(okon != 0))) || (chip.eg_ssg_pgrst_latch[(int)(slot)] != 0)) ? (byte)1 : (byte)0);
            kon_event = ((((nkon != 0) && (!(okon != 0))) || ((okon != 0) && (chip.eg_ssg_repeat_latch[(int)(slot)] != 0))) ? (byte)1 : (byte)0);
            koff_event = (((okon != 0) && (!(nkon != 0))) ? (byte)1 : (byte)0);
            ssg_level = (level = unchecked((short)(chip.eg_level[(int)(slot)])));
            if ((chip.eg_ssg_inv[(int)(slot)] != 0))
            {
                ssg_level = unchecked((short)((512 - unchecked((int)(level)))));
                ssg_level &= unchecked((short)(1023));
            }
            if ((koff_event != 0))
            {
                level = ssg_level;
            }
            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
            {
                eg_off = unchecked((byte)((unchecked((int)(level)) >> 9)));
            }
            else
            {
                eg_off = (((unchecked((int)(level)) & 1008) == 1008) ? (byte)1 : (byte)0);
            }
            nextlevel = level;
            if ((kon_event != 0))
            {
                nextstate = unchecked((byte)(0));
                if ((chip.eg_ratemax != 0))
                {
                    nextlevel = unchecked((short)(0));
                }
                else if (((((unchecked((int)(chip.eg_state[(int)(slot)])) == 0) && (unchecked((int)(level)) != 0)) && (chip.eg_inc != 0)) && (nkon != 0)))
                {
                    inc = unchecked((short)((((~unchecked((int)(level))) << unchecked((int)(chip.eg_inc))) >> 5)));
                }
            }
            else
            {
                switch (chip.eg_state[(int)(slot)])
                {
                    case 0:
                        if ((unchecked((int)(level)) == 0))
                        {
                            nextstate = unchecked((byte)(1));
                        }
                        else if ((((chip.eg_inc != 0) && (!(chip.eg_ratemax != 0))) && (nkon != 0)))
                        {
                            inc = unchecked((short)((((~unchecked((int)(level))) << unchecked((int)(chip.eg_inc))) >> 5)));
                        }
                        break;
                    case 1:
                        if (((unchecked((int)(level)) >> 4) == (unchecked((int)(chip.eg_sl[(int)(1)])) << 1)))
                        {
                            nextstate = unchecked((byte)(2));
                        }
                        else if (((!(eg_off != 0)) && (chip.eg_inc != 0)))
                        {
                            inc = unchecked((short)((1 << (unchecked((int)(chip.eg_inc)) - 1))));
                            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
                            {
                                inc <<= 2;
                            }
                        }
                        break;
                    case 2:
                    case 3:
                        if (((!(eg_off != 0)) && (chip.eg_inc != 0)))
                        {
                            inc = unchecked((short)((1 << (unchecked((int)(chip.eg_inc)) - 1))));
                            if ((chip.eg_ssg_enable[(int)(slot)] != 0))
                            {
                                inc <<= 2;
                            }
                        }
                        break;
                    default:
                        break;
                }
                if ((!(nkon != 0)))
                {
                    nextstate = unchecked((byte)(3));
                }
            }
            if ((chip.eg_kon_csm[(int)(slot)] != 0))
            {
                nextlevel |= unchecked((short)((unchecked((int)(chip.eg_tl[(int)(1)])) << 3)));
            }
            if (((((!(kon_event != 0)) && (!(chip.eg_ssg_hold_up_latch[(int)(slot)] != 0))) && (unchecked((int)(chip.eg_state[(int)(slot)])) != 0)) && (eg_off != 0)))
            {
                nextstate = unchecked((byte)(3));
                nextlevel = unchecked((short)(1023));
            }
            nextlevel += inc;
            chip.eg_kon[(int)(slot)] = chip.eg_kon_latch[(int)(slot)];
            chip.eg_level[(int)(slot)] = unchecked((ushort)((unchecked((int)(unchecked((ushort)(nextlevel)))) & 1023)));
            chip.eg_state[(int)(slot)] = nextstate;
        }
    }

    private void OPN2_EnvelopePrepare(State chip)
    {
        unchecked
        {
            byte rate = default;
            byte sum = default;
            byte inc = unchecked((byte)(0));
            uint slot = chip.cycles;
            byte rate_sel = default;
            rate = unchecked((byte)(((unchecked((int)(chip.eg_rate)) << 1) + unchecked((int)(chip.eg_ksv)))));
            if ((unchecked((int)(rate)) > 63))
            {
                rate = unchecked((byte)(63));
            }
            sum = unchecked((byte)((((unchecked((int)(rate)) >> 2) + unchecked((int)(chip.eg_shift_lock))) & 15)));
            if (((unchecked((int)(chip.eg_rate)) != 0) && (unchecked((int)(chip.eg_quotient)) == 2)))
            {
                if ((unchecked((int)(rate)) < 48))
                {
                    switch (sum)
                    {
                        case 12:
                            inc = unchecked((byte)(1));
                            break;
                        case 13:
                            inc = unchecked((byte)(((unchecked((int)(rate)) >> 1) & 1)));
                            break;
                        case 14:
                            inc = unchecked((byte)((unchecked((int)(rate)) & 1)));
                            break;
                        default:
                            break;
                    }
                }
                else
                {
                    int index = ((rate & 3) << 2) + chip.eg_timer_low_lock;
                    inc = unchecked((byte)(eg_stephi[index] + (uint)(rate >> 2) - 11u));
                    if ((unchecked((int)(inc)) > 4))
                    {
                        inc = unchecked((byte)(4));
                    }
                }
            }
            chip.eg_inc = inc;
            chip.eg_ratemax = (((unchecked((int)(rate)) >> 1) == 31) ? (byte)1 : (byte)0);
            rate_sel = chip.eg_state[(int)(slot)];
            if ((((chip.eg_kon[(int)(slot)] != 0) && (chip.eg_ssg_repeat_latch[(int)(slot)] != 0)) || ((!(chip.eg_kon[(int)(slot)] != 0)) && (chip.eg_kon_latch[(int)(slot)] != 0))))
            {
                rate_sel = unchecked((byte)(0));
            }
            switch (rate_sel)
            {
                case 0:
                    chip.eg_rate = chip.ar[(int)(slot)];
                    break;
                case 1:
                    chip.eg_rate = chip.dr[(int)(slot)];
                    break;
                case 2:
                    chip.eg_rate = chip.sr[(int)(slot)];
                    break;
                case 3:
                    chip.eg_rate = unchecked((byte)(((unchecked((int)(chip.rr[(int)(slot)])) << 1) | 1)));
                    break;
                default:
                    break;
            }
            chip.eg_ksv = unchecked((byte)((unchecked((int)(chip.pg_kcode)) >> (unchecked((int)(chip.ks[(int)(slot)])) ^ 3))));
            if ((chip.am[(int)(slot)] != 0))
            {
                chip.eg_lfo_am = unchecked((byte)((unchecked((int)(chip.lfo_am)) >> unchecked((int)(eg_am_shift[(int)(chip.ams[(int)(chip.channel)])])))));
            }
            else
            {
                chip.eg_lfo_am = unchecked((byte)(0));
            }
            chip.eg_tl[(int)(1)] = chip.eg_tl[(int)(0)];
            chip.eg_tl[(int)(0)] = chip.tl[(int)(slot)];
            chip.eg_sl[(int)(1)] = chip.eg_sl[(int)(0)];
            chip.eg_sl[(int)(0)] = chip.sl[(int)(slot)];
        }
    }

    private void OPN2_EnvelopeGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + unchecked((uint)(23))) % unchecked((uint)(24)));
            ushort level = default;
            level = chip.eg_level[(int)(slot)];
            if ((chip.eg_ssg_inv[(int)(slot)] != 0))
            {
                level = unchecked((ushort)((512 - unchecked((int)(level)))));
            }
            if ((chip.mode_test_21[(int)(5)] != 0))
            {
                level = unchecked((ushort)(0));
            }
            level &= unchecked((ushort)(1023));
            level += unchecked((ushort)(chip.eg_lfo_am));
            if ((!((chip.mode_csm != 0) && (chip.channel == unchecked((uint)((2 + 1)))))))
            {
                level += unchecked((ushort)((unchecked((int)(chip.eg_tl[(int)(0)])) << 3)));
            }
            if ((unchecked((int)(level)) > 1023))
            {
                level = unchecked((ushort)(1023));
            }
            chip.eg_out[(int)(slot)] = level;
        }
    }

    private void OPN2_KeyOn(State chip)
    {
        unchecked
        {
            uint slot = chip.cycles;
            uint chan = chip.channel;
            chip.eg_kon_latch[(int)(slot)] = chip.mode_kon[(int)(slot)];
            chip.eg_kon_csm[(int)(slot)] = unchecked((byte)(0));
            if (((chip.channel == unchecked((uint)(2))) && (chip.mode_kon_csm != 0)))
            {
                chip.eg_kon_latch[(int)(slot)] = unchecked((byte)(1));
                chip.eg_kon_csm[(int)(slot)] = unchecked((byte)(1));
            }
            if ((chip.cycles == unchecked((uint)(chip.mode_kon_channel))))
            {
                chip.mode_kon[(int)(chan)] = chip.mode_kon_operator[(int)(0)];
                chip.mode_kon[(int)((chan + unchecked((uint)(12))))] = chip.mode_kon_operator[(int)(1)];
                chip.mode_kon[(int)((chan + unchecked((uint)(6))))] = chip.mode_kon_operator[(int)(2)];
                chip.mode_kon[(int)((chan + unchecked((uint)(18))))] = chip.mode_kon_operator[(int)(3)];
            }
        }
    }
}
