
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void InitializeTimingState()
        {
            _state.lfo_am_inc = LfoAmplitudeIncrement;
            _state.lfo_pm_inc = LfoPhaseIncrement;
            _state.noise_f = NoiseIncrement;
            _state.eg_timer_add = 1u << 16;
            _state.eg_timer_overflow = 1u << 16;
        }
        private static void InitializeSynthesisTables()
        {
            unchecked
            {
                int i = default;
                int x = default;
                int n = default;
                double o = default;
                double m = default;
                for (x = 0; (x < TotalLevelResolution); x++)
                {
                    m = (unchecked((double)((1 << 16))) / Math.Pow(unchecked((double)(2)), ((unchecked((double)((x + 1))) * ((128.0 / unchecked((double)(WaveformLength))) / 4.0)) / 8.0)));
                    m = Math.Floor(m);
                    n = unchecked((int)(m));
                    n >>= 4;
                    if (((n & 1) != 0)) n = ((n >> 1) + 1); else n = (n >> 1);
                    TotalLevelTable[(int)(((x * 2) + 0))] = n;
                    TotalLevelTable[(int)(((x * 2) + 1))] = (-TotalLevelTable[(int)(((x * 2) + 0))]);
                    for (i = 1; (i < TotalLevelBandCount); i++)
                    {
                        TotalLevelTable[(int)((((x * 2) + 0) + ((i * TotalLevelSignCount) * TotalLevelResolution)))] = (TotalLevelTable[(int)(((x * 2) + 0))] >> i);
                        TotalLevelTable[(int)((((x * 2) + 1) + ((i * TotalLevelSignCount) * TotalLevelResolution)))] = (-TotalLevelTable[(int)((((x * 2) + 0) + ((i * TotalLevelSignCount) * TotalLevelResolution)))]);
                    }
                }
                for (i = 0; (i < WaveformLength); i++)
                {
                    m = Math.Sin(((unchecked((double)(((i * 2) + 1))) * Math.PI) / unchecked((double)(WaveformLength))));
                    if ((m > 0.0)) o = ((unchecked((double)(8)) * Math.Log((1.0 / m))) / Math.Log(unchecked((double)(2)))); else o = ((unchecked((double)(8)) * Math.Log(((-1.0) / m))) / Math.Log(unchecked((double)(2))));
                    o = (o / ((128.0 / unchecked((double)(WaveformLength))) / unchecked((double)(4))));
                    n = unchecked((int)((2.0 * o)));
                    if (((n & 1) != 0)) n = ((n >> 1) + 1); else n = (n >> 1);
                    SineWaveformTable[(int)(i)] = unchecked((uint)(((n * 2) + ((m >= 0.0) ? 0 : 1))));
                    if (((i & (WaveformLength / 2)) != 0)) SineWaveformTable[(int)(((1 * WaveformLength) + i))] = unchecked((uint)(TotalLevelTableLength)); else SineWaveformTable[(int)(((1 * WaveformLength) + i))] = SineWaveformTable[(int)(i)];
                }
            }
        }
    }
}
