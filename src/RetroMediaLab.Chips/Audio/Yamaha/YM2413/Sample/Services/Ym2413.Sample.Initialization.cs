
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void OPLL_initalize()
        {
            ym2413.lfo_am_inc = 1u << 18;
            ym2413.lfo_pm_inc = 1u << 14;
            ym2413.noise_f = 1u << 16;
            ym2413.eg_timer_add = 1u << 16;
            ym2413.eg_timer_overflow = 1u << 16;
        }
        private static int init_tables()
        {
            unchecked
            {
                int i = default;
                int x = default;
                int n = default;
                double o = default;
                double m = default;
                for (x = 0; (x < 256); x++)
                {
                    m = (unchecked((double)((1 << 16))) / pow(unchecked((double)(2)), ((unchecked((double)((x + 1))) * ((128.0 / unchecked((double)((1 << 10)))) / 4.0)) / 8.0)));
                    m = floor(m);
                    n = unchecked((int)(m));
                    n >>= 4;
                    if (((n & 1) != 0)) n = ((n >> 1) + 1); else n = (n >> 1);
                    tl_tab[(int)(((x * 2) + 0))] = n;
                    tl_tab[(int)(((x * 2) + 1))] = (-tl_tab[(int)(((x * 2) + 0))]);
                    for (i = 1; (i < 11); i++)
                    {
                        tl_tab[(int)((((x * 2) + 0) + ((i * 2) * 256)))] = (tl_tab[(int)(((x * 2) + 0))] >> i);
                        tl_tab[(int)((((x * 2) + 1) + ((i * 2) * 256)))] = (-tl_tab[(int)((((x * 2) + 0) + ((i * 2) * 256)))]);
                    }
                }
                for (i = 0; (i < (1 << 10)); i++)
                {
                    m = sin(((unchecked((double)(((i * 2) + 1))) * M_PI) / unchecked((double)((1 << 10)))));
                    if ((m > 0.0)) o = ((unchecked((double)(8)) * log((1.0 / m))) / log(unchecked((double)(2)))); else o = ((unchecked((double)(8)) * log(((-1.0) / m))) / log(unchecked((double)(2))));
                    o = (o / ((128.0 / unchecked((double)((1 << 10)))) / unchecked((double)(4))));
                    n = unchecked((int)((2.0 * o)));
                    if (((n & 1) != 0)) n = ((n >> 1) + 1); else n = (n >> 1);
                    sin_tab[(int)(i)] = unchecked((uint)(((n * 2) + ((m >= 0.0) ? 0 : 1))));
                    if (((i & (1 << (10 - 1))) != 0)) sin_tab[(int)(((1 * (1 << 10)) + i))] = unchecked((uint)(((11 * 2) * 256))); else sin_tab[(int)(((1 * (1 << 10)) + i))] = sin_tab[(int)(i)];
                }
                return 1;
            }
        }
    }
}
