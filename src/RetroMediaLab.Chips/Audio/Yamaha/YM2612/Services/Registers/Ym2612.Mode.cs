
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void OPNWriteMode(int r, int v)
    {
        unchecked
        {
            byte c = default;
            Channel.State CH = default;
            switch (r)
            {
                case 33:
                    break;
                case 34:
                    if (((v & 8) != 0))
                    {
                        ym2612.OPN.lfo_timer_overflow = lfo_samples_per_step[(int)((v & 7))];
                    }
                    else
                    {
                        ym2612.OPN.lfo_timer_overflow = unchecked((uint)(0));
                        ym2612.OPN.lfo_timer = unchecked((uint)(0));
                        ym2612.OPN.lfo_cnt = unchecked((byte)(0));
                        ym2612.OPN.LFO_PM = unchecked((uint)(0));
                        ym2612.OPN.LFO_AM = unchecked((uint)(126));
                    }
                    break;
                case 36:
                    ym2612.OPN.ST.TA = ((ym2612.OPN.ST.TA & 3) | (v << 2));
                    ym2612.OPN.ST.TAL = (1024 - ym2612.OPN.ST.TA);
                    break;
                case 37:
                    ym2612.OPN.ST.TA = ((ym2612.OPN.ST.TA & 1020) | (v & 3));
                    ym2612.OPN.ST.TAL = (1024 - ym2612.OPN.ST.TA);
                    break;
                case 38:
                    ym2612.OPN.ST.TB = v;
                    ym2612.OPN.ST.TBL = ((256 - v) << 4);
                    break;
                case 39:
                    set_timers(v);
                    break;
                case 40:
                    c = unchecked((byte)((v & 3)));
                    if ((unchecked((int)(c)) == 3)) break;
                    if (((v & 4) != 0)) c += unchecked((byte)(3));
                    CH = ym2612.CH[(int)(c)];
                    if (((v & 16) != 0)) FM_KEYON(CH, 0); else FM_KEYOFF(CH, 0);
                    if (((v & 32) != 0)) FM_KEYON(CH, 2); else FM_KEYOFF(CH, 2);
                    if (((v & 64) != 0)) FM_KEYON(CH, 1); else FM_KEYOFF(CH, 1);
                    if (((v & 128) != 0)) FM_KEYON(CH, 3); else FM_KEYOFF(CH, 3);
                    break;
            }
        }
    }
}
