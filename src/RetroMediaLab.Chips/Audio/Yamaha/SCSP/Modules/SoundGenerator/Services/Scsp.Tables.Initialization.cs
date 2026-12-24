namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static int RoundSoundTableValue(double value) => (int)(value + 0.5);

    private void InitializeLegacyTables()
    {
        for (int i = 0; i < LegacyEnvelopeLength; i++)
        {
            double x = Math.Pow((double)(LegacyEnvelopeMask - i) / LegacyEnvelopeLength, 7);
            x *= LegacyEnvelopeLength;
            _legacyEnvelope[i] = LegacyEnvelopeMask - (int)x;

            x = Math.Pow((double)i / LegacyEnvelopeLength, 1);
            x *= LegacyEnvelopeLength;
            _legacyEnvelope[i + LegacyEnvelopeLength] = LegacyEnvelopeMask - (int)x;
        }

        for (int i = 0, j = 0; i < LegacyLfoRateCount; i++)
        {
            j += 1 << (i >> 2);
            double x = (LegacySampleRate / 256.0) / j;
            _legacyLfoStep[LegacyLfoRateCount - 1 - i] = RoundSoundTableValue(x * ((double)LegacyLfoLength / LegacySampleRate) *
                (1 << LegacyLfoFractionBits));
        }

        for (int i = 0; i < LegacyLfoLength; i++)
        {
            _legacyLfoSawEnvelope[i] = LegacyLfoMask - i;
            if (i < LegacyLfoLength / 2)
                _legacyLfoSquareEnvelope[i] = LegacyLfoMask;
            else
                _legacyLfoSquareEnvelope[i] = 0;

            if (i < LegacyLfoLength / 2)
                _legacyLfoTriangleEnvelope[i] = LegacyLfoMask - i * 2;
            else
                _legacyLfoTriangleEnvelope[i] = (i - LegacyLfoLength / 2) * 2;

            _legacyLfoNoiseEnvelope[i] = _registers.NextRandom() & LegacyLfoMask;
            _legacyLfoSawFrequency[(i + 512) & LegacyLfoMask] = i - LegacyLfoLength / 2;

            if (i < LegacyLfoLength / 2)
                _legacyLfoSquareFrequency[i] = LegacyLfoMask - LegacyLfoLength / 2 - 128;
            else
                _legacyLfoSquareFrequency[i] = 0 - LegacyLfoLength / 2 + 128;

            if (i < LegacyLfoLength / 2)
                _legacyLfoTriangleFrequency[(i + 768) & LegacyLfoMask] = i * 2 - LegacyLfoLength / 2;
            else
                _legacyLfoTriangleFrequency[(i + 768) & LegacyLfoMask] =
                    LegacyLfoMask - (i - LegacyLfoLength / 2) * 2 - LegacyLfoLength / 2 + 1;

            _legacyLfoNoiseFrequency[i] = _legacyLfoNoiseEnvelope[i] - LegacyLfoLength / 2;
        }

        for (int i = 0; i < 4; i++)
        {
            _legacyAttackRate[i] = 0;
            _legacyDecayRate[i] = 0;
        }

        for (int i = 0; i < 60; i++)
        {
            double x = 1.0 + (i & 3) * 0.25;
            x *= 1 << (i >> 2);
            x *= LegacyEnvelopeLength << LegacyEnvelopeFractionBits;
            _legacyAttackRate[i + 4] = RoundSoundTableValue(x / LegacyAttackRate);
            _legacyDecayRate[i + 4] = RoundSoundTableValue(x / LegacyDecayRate);

            if (_legacyAttackRate[i + 4] == 0) _legacyAttackRate[i + 4] = 1;
            if (_legacyDecayRate[i + 4] == 0) _legacyDecayRate[i + 4] = 1;
        }

        _legacyAttackRate[63] = LegacyEnvelopeAttackEnd;
        _legacyDecayRate[61] = _legacyDecayRate[60];
        _legacyDecayRate[62] = _legacyDecayRate[60];
        _legacyDecayRate[63] = _legacyDecayRate[60];

        for (int i = 64; i < LegacyEnvelopeRateCount; i++)
        {
            _legacyAttackRate[i] = _legacyAttackRate[63];
            _legacyDecayRate[i] = _legacyDecayRate[63];
        }

        for (int i = 0; i < LegacyTotalLevelCount; i++)
            _legacyTotalLevel[i] = RoundSoundTableValue(Math.Pow(10, i * -0.3762 / 20) * (double)LegacyTotalLevelUnit);
    }

    private void InitializeScsp2Tables()
    {
        for (int i = 0; i < Scsp2TableLength; i++)
        {
            double x = Math.Pow((double)(Scsp2TableMask - i) / Scsp2TableLength, 4) * Scsp2TableLength;
            _scsp2Envelope[i] = Scsp2TableMask - (int)Math.Floor(x);
            _scsp2Envelope[i + Scsp2TableLength] = Scsp2TableMask - i;
        }

        for (int i = 0, divider = 0; i < Scsp2LfoRateCount; i++)
        {
            divider += 1 << (i >> 2);
            double frequency = ((double)Scsp2SampleRate / 256.0) / divider;
            double step = frequency / Scsp2SampleRate * Scsp2TableLength;
            _scsp2LfoStep[Scsp2LfoRateCount - 1 - i] = RoundSoundTableValue(step * (1 << Scsp2FractionBits));
        }

        for (int i = 0; i < Scsp2TableLength; i++)
        {
            _scsp2Amplitude[0, i] = i;
            _scsp2Amplitude[1, i] = i < Scsp2TableLength / 2 ? 0 : Scsp2TableMask;
            _scsp2Amplitude[2, i] = i < Scsp2TableLength / 2 ? i * 2 : Scsp2TableMask - (i - Scsp2TableLength / 2) * 2;
            _scsp2Amplitude[3, i] = _registers.NextRandom() & Scsp2TableMask;
            _scsp2Frequency[0, i] = i < Scsp2TableLength / 2 ? i : i - Scsp2TableLength;
            _scsp2Frequency[1, i] = i < Scsp2TableLength / 2 ? Scsp2TableMask - Scsp2TableLength / 2 : -Scsp2TableLength / 2;
            _scsp2Frequency[2, i] = i < Scsp2TableLength / 4 ? i * 2 : i < Scsp2TableLength * 3 / 4 ? Scsp2TableMask - i * 2 : i * 2 - Scsp2TableLength * 2;
            _scsp2Frequency[3, i] = _scsp2Amplitude[3, i] - Scsp2TableLength / 2;
        }

        for (int i = 0; i < 60; i++)
        {
            double x = (1.0 + (i & 3) * 0.25) * (1 << (i >> 2)) * Scsp2DecayStart;
            _scsp2AttackRate[i + 4] = Math.Max(RoundSoundTableValue(x / Scsp2AttackTime), 1);
            _scsp2DecayRate[i + 4] = Math.Max(RoundSoundTableValue(x / Scsp2DecayTime), 1);
        }
        _scsp2AttackRate[63] = Scsp2DecayStart - 1;
        _scsp2DecayRate[61] = _scsp2DecayRate[62] = _scsp2DecayRate[63] = _scsp2DecayRate[60];
        for (int i = 64; i < Scsp2EnvelopeRateCount; i++)
        {
            _scsp2AttackRate[i] = _scsp2AttackRate[63];
            _scsp2DecayRate[i] = _scsp2DecayRate[63];
        }

        for (int i = 0; i < Scsp2TotalLevelCount; i++)
            _scsp2TotalLevel[i] = RoundSoundTableValue(Math.Pow(2, -(i / 16.0)) * Scsp2VolumeUnit);
    }
}
