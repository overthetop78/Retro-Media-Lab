
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void update_phase_lfo_slot(Operator.State SLOT, uint pm, byte kc, uint fc)
    {
        unchecked
        {
            int lfo_fn_offset = lfo_pm_table[(int)((((fc & unchecked((uint)(2032))) << 4) + pm))];
            if ((lfo_fn_offset != 0))
            {
                byte blk = unchecked((byte)((fc >> 11)));
                fc = (((fc << 1) + unchecked((uint)(lfo_fn_offset))) & unchecked((uint)(4095)));
                fc = ((((fc << unchecked((int)(blk))) >> 2) + unchecked((uint)(DetuneTable[(SLOT.DetuneIndex << 5) + (int)kc]))) & unchecked((uint)(((1 << 17) - 1))));
                SLOT.phase += ((fc * SLOT.mul) >> 1);
            }
            else
            {
                SLOT.phase += unchecked((uint)(SLOT.Incr));
            }
        }
    }
    private void update_phase_lfo_channel(Channel.State CH)
    {
        unchecked
        {
            uint fc = CH.block_fnum;
            int lfo_fn_offset = lfo_pm_table[(int)(((((fc & unchecked((uint)(2032))) << 4) + unchecked((uint)(CH.pms))) + ym2612.OPN.LFO_PM))];
            if ((lfo_fn_offset != 0))
            {
                uint finc = default;
                byte blk = unchecked((byte)((fc >> 11)));
                byte kc = CH.kcode;
                fc = (((fc << 1) + unchecked((uint)(lfo_fn_offset))) & unchecked((uint)(4095)));
                fc = ((fc << unchecked((int)(blk))) >> 2);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.SLOT[(int)(0)].DetuneIndex << 5) + (int)kc]))) & unchecked((uint)(((1 << 17) - 1))));
                CH.SLOT[(int)(0)].phase += ((finc * CH.SLOT[(int)(0)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.SLOT[(int)(2)].DetuneIndex << 5) + (int)kc]))) & unchecked((uint)(((1 << 17) - 1))));
                CH.SLOT[(int)(2)].phase += ((finc * CH.SLOT[(int)(2)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.SLOT[(int)(1)].DetuneIndex << 5) + (int)kc]))) & unchecked((uint)(((1 << 17) - 1))));
                CH.SLOT[(int)(1)].phase += ((finc * CH.SLOT[(int)(1)].mul) >> 1);
                finc = ((fc + unchecked((uint)(DetuneTable[(CH.SLOT[(int)(3)].DetuneIndex << 5) + (int)kc]))) & unchecked((uint)(((1 << 17) - 1))));
                CH.SLOT[(int)(3)].phase += ((finc * CH.SLOT[(int)(3)].mul) >> 1);
            }
            else
            {
                CH.SLOT[(int)(0)].phase += unchecked((uint)(CH.SLOT[(int)(0)].Incr));
                CH.SLOT[(int)(2)].phase += unchecked((uint)(CH.SLOT[(int)(2)].Incr));
                CH.SLOT[(int)(1)].phase += unchecked((uint)(CH.SLOT[(int)(1)].Incr));
                CH.SLOT[(int)(3)].phase += unchecked((uint)(CH.SLOT[(int)(3)].Incr));
            }
        }
    }
}
