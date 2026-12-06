
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void advance_lfo()
        {
            unchecked
            {
                ym2413.lfo_am_cnt += ym2413.lfo_am_inc;
                if ((ym2413.lfo_am_cnt >= unchecked((uint)((210 << 24))))) ym2413.lfo_am_cnt -= unchecked((uint)((210 << 24)));
                LFO_AM = unchecked((uint)((unchecked((int)(lfo_am_table[(int)((ym2413.lfo_am_cnt >> 24))])) >> 1)));
                ym2413.lfo_pm_cnt += ym2413.lfo_pm_inc;
                LFO_PM = unchecked((int)(((ym2413.lfo_pm_cnt >> 24) & 7u)));
            }
        }
    }
}
