// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static readonly byte[,] AttackRateTable =
    {
       { 4, 4, 4, 4 },
       { 3, 4, 4, 4 },
       { 3, 4, 3, 4 },
       { 3, 3, 3, 4 },

       { 3, 3, 3, 3 },
       { 2, 3, 3, 3 },
       { 2, 3, 2, 3 },
       { 2, 2, 2, 3 },

       { 2, 2, 2, 2 },
       { 1, 2, 2, 2 },
       { 1, 2, 1, 2 },
       { 1, 1, 1, 2 },

       { 1, 1, 1, 1 },
       { 1, 1, 1, 1 },
       { 1, 1, 1, 1 },
       { 1, 1, 1, 1 },
    };

    private static readonly byte[,] DecayRateTable =
    {
       { 1, 1, 1, 1 },
       { 2, 1, 1, 1 },
       { 2, 1, 2, 1 },
       { 2, 2, 2, 1 },

       { 2, 2, 2, 2 },
       { 4, 2, 2, 2 },
       { 4, 2, 4, 2 },
       { 4, 4, 4, 2 },

       { 4, 4, 4, 4 },
       { 8, 4, 4, 4 },
       { 8, 4, 8, 4 },
       { 8, 8, 8, 4 },

       { 8, 8, 8, 8 },
       { 8, 8, 8, 8 },
       { 8, 8, 8, 8 },
       { 8, 8, 8, 8 },
    };

    private static readonly int[] LfoStepTable = {
       0x3fc,
       0x37c,
       0x2fc,
       0x27c,
       0x1fc,
       0x1bc,
       0x17c,
       0x13c,
       0x0fc,
       0x0bc,
       0x0dc,
       0x08c,
       0x07c,
       0x06c,
       0x05c,
       0x04c,

       0x03c,
       0x034,
       0x02c,
       0x024,
       0x01c,
       0x018,
       0x014,
       0x010,
       0x00c,
       0x00a,
       0x008,
       0x006,
       0x004,
       0x003,
       0x002,
       0x001,
    };

    private const ushort EffectiveRateEnd = 0xFFFF;
    private static readonly ushort[,] EnvelopeTable =
    {
        { 8192 >> 0, 4096 >> 0, 4096 >> 0, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 0, 4096 >> 0, 4096 >> 0, 4096 >> 0, 4096 >> 0, 4096 >> 0, 4096 >> 0, EffectiveRateEnd },
        { 4096 >> 0, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 0, 4096 >> 0, 4096 >> 0, 2048 >> 0, 2048 >> 0, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 1, 4096 >> 1, 4096 >> 1, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 1, 4096 >> 1, 4096 >> 1, 4096 >> 1, 4096 >> 1, 4096 >> 1, 4096 >> 1, EffectiveRateEnd },
        { 4096 >> 1, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 1, 4096 >> 1, 4096 >> 1, 2048 >> 1, 2048 >> 1, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 2, 4096 >> 2, 4096 >> 2, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 2, 4096 >> 2, 4096 >> 2, 4096 >> 2, 4096 >> 2, 4096 >> 2, 4096 >> 2, EffectiveRateEnd },
        { 4096 >> 2, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 2, 4096 >> 2, 4096 >> 2, 2048 >> 2, 2048 >> 2, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 3, 4096 >> 3, 4096 >> 3, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 3, 4096 >> 3, 4096 >> 3, 4096 >> 3, 4096 >> 3, 4096 >> 3, 4096 >> 3, EffectiveRateEnd },
        { 4096 >> 3, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 3, 4096 >> 3, 4096 >> 3, 2048 >> 3, 2048 >> 3, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 4, 4096 >> 4, 4096 >> 4, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 4, 4096 >> 4, 4096 >> 4, 4096 >> 4, 4096 >> 4, 4096 >> 4, 4096 >> 4, EffectiveRateEnd },
        { 4096 >> 4, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 4, 4096 >> 4, 4096 >> 4, 2048 >> 4, 2048 >> 4, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 5, 4096 >> 5, 4096 >> 5, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 5, 4096 >> 5, 4096 >> 5, 4096 >> 5, 4096 >> 5, 4096 >> 5, 4096 >> 5, EffectiveRateEnd },
        { 4096 >> 5, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 5, 4096 >> 5, 4096 >> 5, 2048 >> 5, 2048 >> 5, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 6, 4096 >> 6, 4096 >> 6, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 6, 4096 >> 6, 4096 >> 6, 4096 >> 6, 4096 >> 6, 4096 >> 6, 4096 >> 6, EffectiveRateEnd },
        { 4096 >> 6, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 6, 4096 >> 6, 4096 >> 6, 2048 >> 6, 2048 >> 6, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 7, 4096 >> 7, 4096 >> 7, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 7, 4096 >> 7, 4096 >> 7, 4096 >> 7, 4096 >> 7, 4096 >> 7, 4096 >> 7, EffectiveRateEnd },
        { 4096 >> 7, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 7, 4096 >> 7, 4096 >> 7, 2048 >> 7, 2048 >> 7, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 8, 4096 >> 8, 4096 >> 8, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 8, 4096 >> 8, 4096 >> 8, 4096 >> 8, 4096 >> 8, 4096 >> 8, 4096 >> 8, EffectiveRateEnd },
        { 4096 >> 8, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 8, 4096 >> 8, 4096 >> 8, 2048 >> 8, 2048 >> 8, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 9, 4096 >> 9, 4096 >> 9, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 9, 4096 >> 9, 4096 >> 9, 4096 >> 9, 4096 >> 9, 4096 >> 9, 4096 >> 9, EffectiveRateEnd },
        { 4096 >> 9, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 9, 4096 >> 9, 4096 >> 9, 2048 >> 9, 2048 >> 9, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 10, 4096 >> 10, 4096 >> 10, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 10, 4096 >> 10, 4096 >> 10, 4096 >> 10, 4096 >> 10, 4096 >> 10, 4096 >> 10, EffectiveRateEnd },
        { 4096 >> 10, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 10, 4096 >> 10, 4096 >> 10, 2048 >> 10, 2048 >> 10, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 11, 4096 >> 11, 4096 >> 11, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 11, 4096 >> 11, 4096 >> 11, 4096 >> 11, 4096 >> 11, 4096 >> 11, 4096 >> 11, EffectiveRateEnd },
        { 4096 >> 11, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 11, 4096 >> 11, 4096 >> 11, 2048 >> 11, 2048 >> 11, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },

        { 8192 >> 12, 4096 >> 12, 4096 >> 12, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
        { 8192 >> 12, 4096 >> 12, 4096 >> 12, 4096 >> 12, 4096 >> 12, 4096 >> 12, 4096 >> 12, EffectiveRateEnd },
        { 4096 >> 12, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd , EffectiveRateEnd },
        { 4096 >> 12, 4096 >> 12, 4096 >> 12, 2048 >> 12, 2048 >> 12, EffectiveRateEnd, EffectiveRateEnd, EffectiveRateEnd },
    };

}
