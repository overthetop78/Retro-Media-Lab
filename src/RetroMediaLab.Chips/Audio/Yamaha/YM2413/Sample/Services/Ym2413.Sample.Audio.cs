namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void YM2413Update(Span<int> buffer, int length)
        {
            unchecked
            {
                for (int i = 0; i < length; i++)
                {
                    _melodyOutput = 0;
                    _rhythmOutput = 0;
                    advance_lfo();
                    MixChannel(0);
                    MixChannel(1);
                    MixChannel(2);
                    MixChannel(3);
                    MixChannel(4);
                    MixChannel(5);
                    if ((ym2413.rhythm & 0x20) == 0)
                    {
                        MixChannel(6);
                        MixChannel(7);
                        MixChannel(8);
                    }
                    else
                    {
                        rhythm_calc(ym2413.P_CH, ym2413.noise_rng & 1u);
                    }
                    int sampleOutput = (_melodyOutput + _rhythmOutput * 2) * 2;
                    buffer[i * 2] = sampleOutput;
                    buffer[i * 2 + 1] = sampleOutput;
                    advance();
                }
            }
        }
    }
}
