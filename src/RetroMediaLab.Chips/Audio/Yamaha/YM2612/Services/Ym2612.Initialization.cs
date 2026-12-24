
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static int[] CreateDetuneTable()
    {
        int[] table = new int[DetuneLookupLength];
        for (int detune = 0; detune < DetuneMagnitudeCount; detune++)
            for (int key = 0; key < DetuneKeyCodeCount; key++)
            {
                int value = DetuneMagnitudeTable[detune * DetuneKeyCodeCount + key];
                table[detune * DetuneKeyCodeCount + key] = value;
                table[(detune + DetuneMagnitudeCount) * DetuneKeyCodeCount + key] = -value;
            }
        return table;
    }

    private static void InitializeSynthesisTables()
    {
        unchecked
        {
            ReadOnlySpan<byte> lfoPmOutput = LfoPhaseContributionTable;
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
                n <<= 2;
                TotalLevelTable[(int)(((x * TotalLevelSignCount) + 0))] = n;
                TotalLevelTable[(int)(((x * TotalLevelSignCount) + 1))] = (-TotalLevelTable[(int)(((x * TotalLevelSignCount) + 0))]);
                for (i = 1; (i < TotalLevelBandCount); i++)
                {
                    TotalLevelTable[(int)((((x * TotalLevelSignCount) + 0) + ((i * TotalLevelSignCount) * TotalLevelResolution)))] = (TotalLevelTable[(int)(((x * TotalLevelSignCount) + 0))] >> i);
                    TotalLevelTable[(int)((((x * TotalLevelSignCount) + 1) + ((i * TotalLevelSignCount) * TotalLevelResolution)))] = (-TotalLevelTable[(int)((((x * TotalLevelSignCount) + 0) + ((i * TotalLevelSignCount) * TotalLevelResolution)))]);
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
            }
            for (i = 0; (i < LfoDepthCount); i++)
            {
                byte fnum = default;
                for (fnum = unchecked((byte)(0)); (unchecked((int)(fnum)) < LfoFrequencyCount); fnum++)
                {
                    byte value = default;
                    byte step = default;
                    uint offset_depth = unchecked((uint)(i));
                    uint offset_fnum_bit = default;
                    uint bit_tmp = default;
                    for (step = unchecked((byte)(0)); (unchecked((int)(step)) < LfoQuarterStepCount); step++)
                    {
                        value = unchecked((byte)(0));
                        for (bit_tmp = unchecked((uint)(0)); (bit_tmp < unchecked((uint)(LfoFrequencyBitCount))); bit_tmp++)
                        {
                            if (((unchecked((int)(fnum)) & (1 << unchecked((int)(bit_tmp)))) != 0))
                            {
                                offset_fnum_bit = (bit_tmp * unchecked((uint)(LfoDepthCount)));
                                value += lfoPmOutput[(int)((offset_fnum_bit + offset_depth) * LfoQuarterStepCount + step)];
                            }
                        }
                        LfoPhaseTable[(int)((((((unchecked((int)(fnum)) * LfoPeriodStepCount) * LfoDepthCount) + (i * LfoPeriodStepCount)) + unchecked((int)(step))) + 0))] = unchecked((int)(value));
                        LfoPhaseTable[(int)((((((unchecked((int)(fnum)) * LfoPeriodStepCount) * LfoDepthCount) + (i * LfoPeriodStepCount)) + (unchecked((int)(step)) ^ (LfoQuarterStepCount - 1))) + LfoQuarterStepCount))] = unchecked((int)(value));
                        LfoPhaseTable[(int)((((((unchecked((int)(fnum)) * LfoPeriodStepCount) * LfoDepthCount) + (i * LfoPeriodStepCount)) + unchecked((int)(step))) + (2 * LfoQuarterStepCount)))] = (-unchecked((int)(value)));
                        LfoPhaseTable[(int)((((((unchecked((int)(fnum)) * LfoPeriodStepCount) * LfoDepthCount) + (i * LfoPeriodStepCount)) + (unchecked((int)(step)) ^ (LfoQuarterStepCount - 1))) + (3 * LfoQuarterStepCount)))] = (-unchecked((int)(value)));
                    }
                }
            }

        }
    }
}
