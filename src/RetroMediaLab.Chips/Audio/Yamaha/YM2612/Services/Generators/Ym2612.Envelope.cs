
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void FM_KEYON(Channel.State CH, int s)
    {
        unchecked
        {
            Operator.State SLOT = CH.SLOT[(int)(s)];
            if (((!(SLOT.key != 0)) && (!(ym2612.OPN.SL3.key_csm != 0))))
            {
                SLOT.phase = unchecked((uint)(0));
                SLOT.ssgn = unchecked((byte)(0));
                if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) < unchecked((uint)(94))))
                {
                    SLOT.state = unchecked((byte)(((SLOT.volume <= 0) ? ((SLOT.sl == unchecked((uint)(0))) ? 2 : 3) : 4)));
                }
                else
                {
                    SLOT.volume = 0;
                    SLOT.state = unchecked((byte)(((SLOT.sl == unchecked((uint)(0))) ? 2 : 3)));
                }
                if ((((unchecked((int)(SLOT.ssg)) & 8) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0))) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
            }
            SLOT.key = unchecked((byte)(1));
        }
    }
    private void FM_KEYOFF(Channel.State CH, int s)
    {
        unchecked
        {
            Operator.State SLOT = CH.SLOT[(int)(s)];
            if (((SLOT.key != 0) && (!(ym2612.OPN.SL3.key_csm != 0))))
            {
                if ((unchecked((int)(SLOT.state)) > 1))
                {
                    SLOT.state = unchecked((byte)(1));
                    if (((unchecked((int)(SLOT.ssg)) & 8) != 0))
                    {
                        if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)) SLOT.volume = ((512 - SLOT.volume) & ((1 << 10) - 1));
                        if ((SLOT.volume >= 512))
                        {
                            SLOT.volume = ((1 << 10) - 1);
                            SLOT.state = unchecked((byte)(0));
                        }
                        SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                    }
                }
            }
            SLOT.key = unchecked((byte)(0));
        }
    }
    private void advance_eg_channels(Channel.State[] channels, uint eg_cnt)
    {
        unchecked
        {
            foreach (Channel.State CH in channels)
            {
                foreach (Operator.State SLOT in CH.SLOT)
                {
                    switch (SLOT.state)
                    {
                        case 4:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_ar))) - 1)))) != 0)))
                                {
                                    SLOT.volume += (((~SLOT.volume) * unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_ar)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_ar))) & unchecked((uint)(7)))))]))) >> 4);
                                    if ((SLOT.volume <= 0))
                                    {
                                        SLOT.volume = 0;
                                        SLOT.state = unchecked((byte)(((SLOT.sl == unchecked((uint)(0))) ? 2 : 3)));
                                    }
                                    if ((((unchecked((int)(SLOT.ssg)) & 8) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0))) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                }
                                break;
                            }
                        case 3:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_d1r))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & 8) != 0))
                                    {
                                        if ((SLOT.volume < 512))
                                        {
                                            SLOT.volume += (4 * unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_d1r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d1r))) & unchecked((uint)(7)))))])));
                                            if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_d1r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d1r))) & unchecked((uint)(7)))))]));
                                        SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                    }
                                    if ((SLOT.volume >= unchecked((int)(SLOT.sl)))) SLOT.state = unchecked((byte)(2));
                                }
                                break;
                            }
                        case 2:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_d2r))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & 8) != 0))
                                    {
                                        if ((SLOT.volume < 512))
                                        {
                                            SLOT.volume += (4 * unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_d2r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d2r))) & unchecked((uint)(7)))))])));
                                            if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_d2r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d2r))) & unchecked((uint)(7)))))]));
                                        if ((SLOT.volume >= ((1 << 10) - 1))) SLOT.volume = ((1 << 10) - 1);
                                        SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                    }
                                }
                                break;
                            }
                        case 1:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_rr))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & 8) != 0))
                                    {
                                        if ((SLOT.volume < 512)) SLOT.volume += (4 * unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_rr)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_rr))) & unchecked((uint)(7)))))])));
                                        if ((SLOT.volume >= 512))
                                        {
                                            SLOT.volume = ((1 << 10) - 1);
                                            SLOT.state = unchecked((byte)(0));
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(eg_inc[(int)((unchecked((uint)(SLOT.eg_sel_rr)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_rr))) & unchecked((uint)(7)))))]));
                                        if ((SLOT.volume >= ((1 << 10) - 1)))
                                        {
                                            SLOT.volume = ((1 << 10) - 1);
                                            SLOT.state = unchecked((byte)(0));
                                        }
                                    }
                                    SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                }
                                break;
                            }
                    }
                }
            }
        }
    }
}
