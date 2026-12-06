
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void advance_lfo()
    {
        unchecked
        {
            if ((ym2612.OPN.lfo_timer_overflow != 0))
            {
                ym2612.OPN.lfo_timer++;
                if ((ym2612.OPN.lfo_timer >= ym2612.OPN.lfo_timer_overflow))
                {
                    ym2612.OPN.lfo_timer = unchecked((uint)(0));
                    ym2612.OPN.lfo_cnt = unchecked((byte)(((unchecked((int)(ym2612.OPN.lfo_cnt)) + 1) & 127)));
                    if ((unchecked((int)(ym2612.OPN.lfo_cnt)) < 64)) ym2612.OPN.LFO_AM = unchecked((uint)(((unchecked((int)(ym2612.OPN.lfo_cnt)) ^ 63) << 1))); else ym2612.OPN.LFO_AM = unchecked((uint)(((unchecked((int)(ym2612.OPN.lfo_cnt)) & 63) << 1)));
                    ym2612.OPN.LFO_PM = unchecked((uint)((unchecked((int)(ym2612.OPN.lfo_cnt)) >> 2)));
                }
            }
        }
    }
}
