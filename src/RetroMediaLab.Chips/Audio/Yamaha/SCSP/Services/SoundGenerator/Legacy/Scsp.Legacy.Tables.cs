// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int LegacyFrequencyFractionBits = 10;
    private const int LegacyEnvelopeFractionBits = 10;
    private const int LegacyEnvelopeLength = 1 << 10;
    private const int LegacyEnvelopeMask = LegacyEnvelopeLength - 1;
    private const int LegacyEnvelopeAttackStart = 0;
    private const int LegacyEnvelopeDecayStart = LegacyEnvelopeLength << LegacyEnvelopeFractionBits;
    private const int LegacyEnvelopeAttackEnd = LegacyEnvelopeDecayStart - 1;
    private const int LegacyEnvelopeDecayEnd = ((2 * LegacyEnvelopeLength) << LegacyEnvelopeFractionBits) - 1;
    private const int LegacyLfoLength = 1 << 10;
    private const int LegacyLfoMask = LegacyLfoLength - 1;
    private const int LegacyLfoFractionBits = 10;
    private const int LegacyRamMask = 0x80000 - 1;
    private const int LegacyAttackRate = 8 * 44100;
    private const int LegacyDecayRate = 12 * LegacyAttackRate;
    private readonly int[] _legacyEnvelope = new int[LegacyEnvelopeLength * 2];
    private readonly int[] _legacyLfoSawEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSquareEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoTriangleEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoNoiseEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSawFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSquareFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoTriangleFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoNoiseFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyAttackRate = new int[0x40 + 0x20];
    private readonly int[] _legacyDecayRate = new int[0x40 + 0x20];
    private readonly int[] _legacyNullRate = new int[0x20];
    private readonly int[] _legacyLfoStep = new int[32];
    private readonly int[] _legacyTotalLevel = new int[256];

    private static int LegacyRound(double value) => (int)(value + 0.5);

    private void InitializeLegacyTables()
    {
        const int frequency = 44100;
        for (int i = 0; i < LegacyEnvelopeLength; i++)
        {
            double x = Math.Pow((double)(LegacyEnvelopeMask - i) / LegacyEnvelopeLength, 7);
            x *= LegacyEnvelopeLength;
            _legacyEnvelope[i] = LegacyEnvelopeMask - (int)x;

            x = Math.Pow((double)i / LegacyEnvelopeLength, 1);
            x *= LegacyEnvelopeLength;
            _legacyEnvelope[i + LegacyEnvelopeLength] = LegacyEnvelopeMask - (int)x;
        }

        for (int i = 0, j = 0; i < 32; i++)
        {
            j += 1 << (i >> 2);
            double x = (frequency / 256.0) / j;
            _legacyLfoStep[31 - i] = LegacyRound(x * ((double)LegacyLfoLength / frequency) *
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
            _legacyAttackRate[i + 4] = LegacyRound(x / LegacyAttackRate);
            _legacyDecayRate[i + 4] = LegacyRound(x / LegacyDecayRate);

            if (_legacyAttackRate[i + 4] == 0) _legacyAttackRate[i + 4] = 1;
            if (_legacyDecayRate[i + 4] == 0) _legacyDecayRate[i + 4] = 1;
        }

        _legacyAttackRate[63] = LegacyEnvelopeAttackEnd;
        _legacyDecayRate[61] = _legacyDecayRate[60];
        _legacyDecayRate[62] = _legacyDecayRate[60];
        _legacyDecayRate[63] = _legacyDecayRate[60];

        for (int i = 64; i < 96; i++)
        {
            _legacyAttackRate[i] = _legacyAttackRate[63];
            _legacyDecayRate[i] = _legacyDecayRate[63];
            _legacyNullRate[i - 64] = 0;
        }

        for (int i = 0; i < 256; i++)
            _legacyTotalLevel[i] = LegacyRound(Math.Pow(10, i * -0.3762 / 20) * 1024.0);
    }

}
