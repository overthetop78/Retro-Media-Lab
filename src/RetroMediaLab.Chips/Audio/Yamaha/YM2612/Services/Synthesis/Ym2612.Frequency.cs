
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void refresh_fc_eg_slot(Operator.State SLOT, uint fc, uint kc)
    {
        unchecked
        {
            fc += unchecked((uint)(DetuneTable[(SLOT.DetuneIndex << 5) + (int)kc]));
            fc &= unchecked((uint)(((1 << 17) - 1)));
            SLOT.Incr = unchecked((int)(((fc * SLOT.mul) >> 1)));
            kc = (kc >> unchecked((int)(SLOT.KSR)));
            if ((unchecked((uint)(SLOT.ksr)) != kc))
            {
                SLOT.ksr = unchecked((byte)(kc));
                if (((SLOT.ar + kc) < unchecked((uint)((32 + 62)))))
                {
                    SLOT.eg_sh_ar = eg_rate_shift[(int)((SLOT.ar + kc))];
                    SLOT.eg_sel_ar = eg_rate_select[(int)((SLOT.ar + kc))];
                }
                else
                {
                    SLOT.eg_sh_ar = unchecked((byte)(0));
                    SLOT.eg_sel_ar = unchecked((byte)((18 * 8)));
                }
                SLOT.eg_sh_d1r = eg_rate_shift[(int)((SLOT.d1r + kc))];
                SLOT.eg_sel_d1r = eg_rate_select[(int)((SLOT.d1r + kc))];
                SLOT.eg_sh_d2r = eg_rate_shift[(int)((SLOT.d2r + kc))];
                SLOT.eg_sel_d2r = eg_rate_select[(int)((SLOT.d2r + kc))];
                SLOT.eg_sh_rr = eg_rate_shift[(int)((SLOT.rr + kc))];
                SLOT.eg_sel_rr = eg_rate_select[(int)((SLOT.rr + kc))];
            }
        }
    }
    private void refresh_fc_eg_chan(Channel.State CH)
    {
        unchecked
        {
            if ((CH.SLOT[(int)(0)].Incr == (-1)))
            {
                int fc = unchecked((int)(CH.fc));
                int kc = unchecked((int)(CH.kcode));
                refresh_fc_eg_slot(CH.SLOT[(int)(0)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.SLOT[(int)(2)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.SLOT[(int)(1)], unchecked((uint)(fc)), unchecked((uint)(kc)));
                refresh_fc_eg_slot(CH.SLOT[(int)(3)], unchecked((uint)(fc)), unchecked((uint)(kc)));
            }
        }
    }
}
