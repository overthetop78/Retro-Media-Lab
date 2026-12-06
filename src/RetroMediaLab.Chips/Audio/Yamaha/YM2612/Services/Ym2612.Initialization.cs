
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static readonly int[] DetuneTable = CreateDetuneTable();
    private static int[] CreateDetuneTable()
    {
        int[] table = new int[256];
        for (int detune = 0; detune < 4; detune++)
            for (int key = 0; key < 32; key++)
            {
                int value = dt_tab[detune * 32 + key];
                table[detune * 32 + key] = value;
                table[(detune + 4) * 32 + key] = -value;
            }
        return table;
    }

    private static void init_tables()
    {
        unchecked
        {
            ReadOnlySpan<byte> lfoPmOutput = lfo_pm_output_data;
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
                n <<= 2;
                tl_tab[(int)(((x * 2) + 0))] = n;
                tl_tab[(int)(((x * 2) + 1))] = (-tl_tab[(int)(((x * 2) + 0))]);
                for (i = 1; (i < 13); i++)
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
            }
            for (i = 0; (i < 8); i++)
            {
                byte fnum = default;
                for (fnum = unchecked((byte)(0)); (unchecked((int)(fnum)) < 128); fnum++)
                {
                    byte value = default;
                    byte step = default;
                    uint offset_depth = unchecked((uint)(i));
                    uint offset_fnum_bit = default;
                    uint bit_tmp = default;
                    for (step = unchecked((byte)(0)); (unchecked((int)(step)) < 8); step++)
                    {
                        value = unchecked((byte)(0));
                        for (bit_tmp = unchecked((uint)(0)); (bit_tmp < unchecked((uint)(7))); bit_tmp++)
                        {
                            if (((unchecked((int)(fnum)) & (1 << unchecked((int)(bit_tmp)))) != 0))
                            {
                                offset_fnum_bit = (bit_tmp * unchecked((uint)(8)));
                                value += lfoPmOutput[(int)((offset_fnum_bit + offset_depth) * 8 + step)];
                            }
                        }
                        lfo_pm_table[(int)((((((unchecked((int)(fnum)) * 32) * 8) + (i * 32)) + unchecked((int)(step))) + 0))] = unchecked((int)(value));
                        lfo_pm_table[(int)((((((unchecked((int)(fnum)) * 32) * 8) + (i * 32)) + (unchecked((int)(step)) ^ 7)) + 8))] = unchecked((int)(value));
                        lfo_pm_table[(int)((((((unchecked((int)(fnum)) * 32) * 8) + (i * 32)) + unchecked((int)(step))) + 16))] = (-unchecked((int)(value)));
                        lfo_pm_table[(int)((((((unchecked((int)(fnum)) * 32) * 8) + (i * 32)) + (unchecked((int)(step)) ^ 7)) + 24))] = (-unchecked((int)(value)));
                    }
                }
            }

        }
    }
}
