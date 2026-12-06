
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void YM2413ResetChip()
        {
            unchecked
            {
                int c = default;
                int s = default;
                int i = default;
                ym2413.eg_timer = 0u;
                ym2413.eg_cnt = 0u;
                ym2413.noise_rng = 1u;
                for (i = 0; (i < 19); i++)
                {
                    for (c = 0; (c < 8); c++)
                    {
                        ym2413.inst_tab[((int)(i) * 8) + ((int)(c))] = InstrumentRom[((int)(i) * 8) + ((int)(c))];
                    }
                }
                OPLLWriteReg(14, 0);
                for (i = 63; (i >= 16); i--) OPLLWriteReg(i, 0);
                for (c = 0; (c < 9); c++)
                {
                    ChannelState CH = ym2413.P_CH[(int)(c)];
                    for (s = 0; (s < 2); s++)
                    {
                        CH.SLOT[(int)(s)].wavetable = 0u;
                        CH.SLOT[(int)(s)].state = 0;
                        CH.SLOT[(int)(s)].volume = ((1 << (10 - 3)) - 1);
                    }
                }
            }
        }
    }
}
