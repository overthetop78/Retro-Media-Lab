
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void reset_channels(Channel.State[] CH, int num)
    {
        unchecked
        {
            int c = default;
            int s = default;
            for (c = 0; (c < num); c++)
            {
                CH[(int)(c)].mem_value = 0;
                CH[(int)(c)].op1_out[(int)(0)] = 0;
                CH[(int)(c)].op1_out[(int)(1)] = 0;
                for (s = 0; (s < 4); s++)
                {
                    CH[(int)(c)].SLOT[(int)(s)].Incr = (-1);
                    CH[(int)(c)].SLOT[(int)(s)].key = unchecked((byte)(0));
                    CH[(int)(c)].SLOT[(int)(s)].phase = unchecked((uint)(0));
                    CH[(int)(c)].SLOT[(int)(s)].ssgn = unchecked((byte)(0));
                    CH[(int)(c)].SLOT[(int)(s)].state = unchecked((byte)(0));
                    CH[(int)(c)].SLOT[(int)(s)].volume = ((1 << 10) - 1);
                    CH[(int)(c)].SLOT[(int)(s)].vol_out = unchecked((uint)(((1 << 10) - 1)));
                }
            }
        }
    }
    private void YM2612ResetChip()
    {
        unchecked
        {
            int i = default;
            ym2612.OPN.eg_timer = unchecked((uint)(0));
            ym2612.OPN.eg_cnt = unchecked((uint)(0));
            ym2612.OPN.lfo_timer_overflow = unchecked((uint)(0));
            ym2612.OPN.lfo_timer = unchecked((uint)(0));
            ym2612.OPN.lfo_cnt = unchecked((byte)(0));
            ym2612.OPN.LFO_AM = unchecked((uint)(126));
            ym2612.OPN.LFO_PM = unchecked((uint)(0));
            ym2612.OPN.ST.TAC = 0;
            ym2612.OPN.ST.TBC = 0;
            ym2612.OPN.SL3.key_csm = unchecked((byte)(0));
            ym2612.dacen = unchecked((byte)(0));
            ym2612.dacout = 0;
            set_timers(48);
            ym2612.OPN.ST.TB = 0;
            ym2612.OPN.ST.TBL = (256 << 4);
            ym2612.OPN.ST.TA = 0;
            ym2612.OPN.ST.TAL = 1024;
            reset_channels(ym2612.CH, 6);
            for (i = 182; (i >= 180); i--)
            {
                OPNWriteReg(i, 192);
                OPNWriteReg((i | 256), 192);
            }
            for (i = 178; (i >= 48); i--)
            {
                OPNWriteReg(i, 0);
                OPNWriteReg((i | 256), 0);
            }
        }
    }
}
