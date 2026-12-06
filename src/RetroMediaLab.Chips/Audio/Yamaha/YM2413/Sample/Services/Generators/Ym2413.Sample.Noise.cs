namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void AdvanceNoise()
        {
            unchecked
            {
                uint i = default;
                ym2413.noise_p += ym2413.noise_f;
                i = (ym2413.noise_p >> 16);
                ym2413.noise_p &= unchecked((uint)(((1 << 16) - 1)));
                while ((i != 0))
                {
                    if (((ym2413.noise_rng & 1u) != 0)) ym2413.noise_rng ^= 8389378u;
                    ym2413.noise_rng >>= 1;
                    i--;
                }
            }
        }
    }
}
