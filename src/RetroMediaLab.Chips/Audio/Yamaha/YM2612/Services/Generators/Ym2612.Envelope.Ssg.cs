
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void update_ssg_eg_channels(Channel.State[] channels)
    {
        unchecked
        {
            foreach (Channel.State CH in channels)
            {
                foreach (Operator.State SLOT in CH.SLOT)
                {
                    if (((((unchecked((int)(SLOT.ssg)) & 8) != 0) && (SLOT.volume >= 512)) && (unchecked((int)(SLOT.state)) > 1)))
                    {
                        if (((unchecked((int)(SLOT.ssg)) & 1) != 0))
                        {
                            if (((unchecked((int)(SLOT.ssg)) & 2) != 0)) SLOT.ssgn = unchecked((byte)(4));
                            if (((unchecked((int)(SLOT.state)) != 4) && (!((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)))) SLOT.volume = ((1 << 10) - 1);
                        }
                        else
                        {
                            if (((unchecked((int)(SLOT.ssg)) & 2) != 0)) SLOT.ssgn ^= unchecked((byte)(4)); else SLOT.phase = unchecked((uint)(0));
                            if ((unchecked((int)(SLOT.state)) != 4))
                            {
                                if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) < unchecked((uint)(94))))
                                {
                                    SLOT.state = unchecked((byte)(((SLOT.volume <= 0) ? ((SLOT.sl == unchecked((uint)(0))) ? 2 : 3) : 4)));
                                }
                                else
                                {
                                    SLOT.volume = 0;
                                    SLOT.state = unchecked((byte)(((SLOT.sl == unchecked((uint)(0))) ? 2 : 3)));
                                }
                            }
                        }
                        if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & 4)) != 0)) SLOT.vol_out = ((unchecked((uint)((512 - SLOT.volume))) & unchecked((uint)(((1 << 10) - 1)))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                    }
                }
            }
        }
    }
}
