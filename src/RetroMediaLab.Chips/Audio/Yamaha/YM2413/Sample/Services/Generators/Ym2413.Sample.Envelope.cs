
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void KEY_ON(OperatorState SLOT, uint key_set)
        {
            unchecked
            {
                if ((!(SLOT.key != 0)))
                {
                    SLOT.state = unchecked((byte)(5));
                }
                SLOT.key |= key_set;
            }
        }
        private void KEY_OFF(OperatorState SLOT, uint key_clr)
        {
            unchecked
            {
                if ((SLOT.key != 0))
                {
                    SLOT.key &= key_clr;
                    if ((!(SLOT.key != 0)))
                    {
                        SLOT.state = unchecked((byte)((((SLOT.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))) ? 0 : 1)));
                    }
                }
            }
        }
        private void AdvanceEnvelope()
        {
            unchecked
            {
                ChannelState CH = default;
                OperatorState op = default;
                ym2413.eg_timer += ym2413.eg_timer_add;
                while ((ym2413.eg_timer >= ym2413.eg_timer_overflow))
                {
                    ym2413.eg_timer -= ym2413.eg_timer_overflow;
                    ym2413.eg_cnt++;
                    for (int channel = 0; channel < 9; channel++)
                    {
                        CH = ym2413.P_CH[channel];
                        for (int slot = 0; slot < 2; slot++)
                        {
                            op = CH.SLOT[slot];
                            switch (op.state)
                            {
                                case 5:
                                    if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                    {
                                        op.state = unchecked((byte)(4));
                                        if (((op.ar + unchecked((uint)(op.ksr))) >= unchecked((uint)((16 + 60)))))
                                        {
                                            op.volume = 0;
                                        }
                                        if ((slot != 0))
                                        {
                                            CH.SLOT[(int)(0)].phase = (CH.SLOT[(int)(1)].phase = unchecked((uint)(0)));
                                        }
                                    }
                                    else if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_dp))) - 1)))) != 0)))
                                    {
                                        op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_dp)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_dp))) & unchecked((uint)(15)))))]));
                                    }
                                    break;
                                case 4:
                                    if ((op.volume == 0))
                                    {
                                        op.state = unchecked((byte)(3));
                                    }
                                    else if ((!((ym2413.eg_cnt & unchecked((uint)((((1 << unchecked((int)(op.eg_sh_ar))) - 1) & (~3))))) != 0)))
                                    {
                                        op.volume += (((~op.volume) * unchecked((int)(eg_mul[(int)((unchecked((uint)(op.eg_sel_ar)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_ar))) & unchecked((uint)(15)))))]))) >> 4);
                                    }
                                    break;
                                case 3:
                                    if ((unchecked((uint)((op.volume & (~7)))) == op.sl))
                                    {
                                        op.state = unchecked((byte)(2));
                                    }
                                    else if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_dr))) - 1)))) != 0)))
                                    {
                                        op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_dr)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_dr))) & unchecked((uint)(15)))))]));
                                        if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                        {
                                            op.state = unchecked((byte)(0));
                                        }
                                    }
                                    break;
                                case 2:
                                    if ((op.eg_type != 0))
                                    {

                                    }
                                    else
                                    {
                                        if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rr))) - 1)))) != 0)))
                                        {
                                            op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_rr)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_rr))) & unchecked((uint)(15)))))]));
                                            if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                            {
                                                op.state = unchecked((byte)(0));
                                            }
                                        }
                                    }
                                    break;
                                case 1:
                                    if (((slot != 0) || (((unchecked((int)(ym2413.rhythm)) & 32) != 0) && (channel >= 6))))
                                    {
                                        if ((op.eg_type != 0))
                                        {
                                            if ((CH.sus != 0))
                                            {
                                                if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rs))) - 1)))) != 0)))
                                                {
                                                    op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_rs)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_rs))) & unchecked((uint)(15)))))]));
                                                    if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                                    {
                                                        op.state = unchecked((byte)(0));
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rr))) - 1)))) != 0)))
                                                {
                                                    op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_rr)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_rr))) & unchecked((uint)(15)))))]));
                                                    if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                                    {
                                                        op.state = unchecked((byte)(0));
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if ((!((ym2413.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rs))) - 1)))) != 0)))
                                            {
                                                op.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(op.eg_sel_rs)) + ((ym2413.eg_cnt >> unchecked((int)(op.eg_sh_rs))) & unchecked((uint)(15)))))]));
                                                if (((op.volume & (~3)) == (((1 << (10 - 3)) - 1) & (~3))))
                                                {
                                                    op.state = unchecked((byte)(0));
                                                }
                                            }
                                        }
                                    }
                                    break;
                                case 0:
                                    op.volume = ((1 << (10 - 3)) - 1);
                                    break;
                                default:
                                    break;
                            }
                        }
                    }
                }
            }
        }
    }
}
