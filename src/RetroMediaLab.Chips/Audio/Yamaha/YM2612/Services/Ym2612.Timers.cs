
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void FM_KEYON_CSM(Channel.State CH, int s)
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
        }
    }
    private void FM_KEYOFF_CSM(Channel.State CH, int s)
    {
        unchecked
        {
            Operator.State SLOT = CH.SLOT[(int)(s)];
            if ((!(SLOT.key != 0)))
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
        }
    }
    private void CSMKeyControll(Channel.State CH)
    {
        unchecked
        {
            FM_KEYON_CSM(CH, 0);
            FM_KEYON_CSM(CH, 2);
            FM_KEYON_CSM(CH, 1);
            FM_KEYON_CSM(CH, 3);
            ym2612.OPN.SL3.key_csm = unchecked((byte)(1));
        }
    }
    private void INTERNAL_TIMER_A()
    {
        unchecked
        {
            if (((ym2612.OPN.ST.mode & unchecked((uint)(1))) != 0))
            {
                ym2612.OPN.ST.TAC--;
                if ((ym2612.OPN.ST.TAC <= 0))
                {
                    if (((ym2612.OPN.ST.mode & unchecked((uint)(4))) != 0)) ym2612.OPN.ST.status |= unchecked((byte)(1));
                    ym2612.OPN.ST.TAC = ym2612.OPN.ST.TAL;
                    if (((ym2612.OPN.ST.mode & unchecked((uint)(192))) == unchecked((uint)(128)))) CSMKeyControll(ym2612.CH[(int)(2)]);
                }
            }
        }
    }
    private void INTERNAL_TIMER_B(int step)
    {
        unchecked
        {
            if (((ym2612.OPN.ST.mode & unchecked((uint)(2))) != 0))
            {
                ym2612.OPN.ST.TBC -= step;
                if ((ym2612.OPN.ST.TBC <= 0))
                {
                    if (((ym2612.OPN.ST.mode & unchecked((uint)(8))) != 0)) ym2612.OPN.ST.status |= unchecked((byte)(2));
                    do
                    {
                        ym2612.OPN.ST.TBC += ym2612.OPN.ST.TBL;
                    } while ((ym2612.OPN.ST.TBC <= 0));
                }
            }
        }
    }
    private void set_timers(int v)
    {
        unchecked
        {
            if ((((ym2612.OPN.ST.mode ^ unchecked((uint)(v))) & unchecked((uint)(192))) != 0))
            {
                ym2612.CH[(int)(2)].SLOT[(int)(0)].Incr = (-1);
                if ((((v & 192) != 128) && (ym2612.OPN.SL3.key_csm != 0)))
                {
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 0);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 2);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 1);
                    FM_KEYOFF_CSM(ym2612.CH[(int)(2)], 3);
                    ym2612.OPN.SL3.key_csm = unchecked((byte)(0));
                }
            }
            if ((((v & 1) != 0) && (!((ym2612.OPN.ST.mode & unchecked((uint)(1))) != 0)))) ym2612.OPN.ST.TAC = ym2612.OPN.ST.TAL;
            if ((((v & 2) != 0) && (!((ym2612.OPN.ST.mode & unchecked((uint)(2))) != 0)))) ym2612.OPN.ST.TBC = ym2612.OPN.ST.TBL;
            ym2612.OPN.ST.status &= unchecked((byte)(((~v) >> 4)));
            ym2612.OPN.ST.mode = unchecked((uint)(v));
        }
    }
}
