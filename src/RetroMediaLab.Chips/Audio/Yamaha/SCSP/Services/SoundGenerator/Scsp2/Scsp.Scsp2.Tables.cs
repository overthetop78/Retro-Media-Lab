// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2007 Theo Berkau
// Copyright 2006 Guillaume Duhamel
// Copyright 2010 Andrew Church
// Translated from Yabause scsp2.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Runtime.ExceptionServices;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void InitializeScsp2Tables()
    {
        const int mask = Scsp2TableLength - 1;
        for (int i = 0; i < Scsp2TableLength; i++)
        {
            double x = Math.Pow((double)(mask - i) / Scsp2TableLength, 4) * Scsp2TableLength;
            _scsp2Envelope[i] = mask - (int)Math.Floor(x);
            _scsp2Envelope[i + Scsp2TableLength] = mask - i;
        }

        for (int i = 0, divider = 0; i < 32; i++)
        {
            divider += 1 << (i >> 2);
            double frequency = (44100.0 / 256.0) / divider;
            double step = frequency / 44100 * Scsp2TableLength;
            _scsp2LfoStep[31 - i] = LegacyRound(step * (1 << Scsp2FractionBits));
        }

        for (int i = 0; i < Scsp2TableLength; i++)
        {
            _scsp2Amplitude[0, i] = i;
            _scsp2Amplitude[1, i] = i < 512 ? 0 : mask;
            _scsp2Amplitude[2, i] = i < 512 ? i * 2 : mask - (i - 512) * 2;
            _scsp2Amplitude[3, i] = _registers.NextRandom() & mask;
            _scsp2Frequency[0, i] = i < 512 ? i : i - Scsp2TableLength;
            _scsp2Frequency[1, i] = i < 512 ? mask - 512 : -512;
            _scsp2Frequency[2, i] = i < 256 ? i * 2 : i < 768 ? mask - i * 2 : i * 2 - 2048;
            _scsp2Frequency[3, i] = _scsp2Amplitude[3, i] - 512;
        }

        for (int i = 0; i < 60; i++)
        {
            double x = (1.0 + (i & 3) * 0.25) * (1 << (i >> 2)) * Scsp2DecayStart;
            _scsp2AttackRate[i + 4] = Math.Max(LegacyRound(x / Scsp2AttackTime), 1);
            _scsp2DecayRate[i + 4] = Math.Max(LegacyRound(x / Scsp2DecayTime), 1);
        }
        _scsp2AttackRate[63] = Scsp2DecayStart - 1;
        _scsp2DecayRate[61] = _scsp2DecayRate[62] = _scsp2DecayRate[63] = _scsp2DecayRate[60];
        for (int i = 64; i < 78; i++)
        {
            _scsp2AttackRate[i] = _scsp2AttackRate[63];
            _scsp2DecayRate[i] = _scsp2DecayRate[63];
        }

        for (int i = 0; i < 256; i++)
            _scsp2TotalLevel[i] = LegacyRound(Math.Pow(2, -(i / 16.0)) * 1024);
    }

    private static readonly Scsp2AudioGenerator[,,,,] Scsp2AudioGenerators =
    {
        {
            {
                { { GenerateNull, GeneratefaslR }, { GeneratefasLr, GeneratefasLR } },
                { { GenerateNull, GeneratefaSlR }, { GeneratefaSLr, GeneratefaSLR } },
            },
            {
                { { GenerateNull, GeneratefAslR }, { GeneratefAsLr, GeneratefAsLR } },
                { { GenerateNull, GeneratefASlR }, { GeneratefASLr, GeneratefASLR } },
            },
        },
        {
            {
                { { GenerateNull, GenerateFaslR }, { GenerateFasLr, GenerateFasLR } },
                { { GenerateNull, GenerateFaSlR }, { GenerateFaSLr, GenerateFaSLR } },
            },
            {
                { { GenerateNull, GenerateFAslR }, { GenerateFAsLr, GenerateFAsLR } },
                { { GenerateNull, GenerateFASlR }, { GenerateFASLr, GenerateFASLR } },
            },
        },
    };

}
