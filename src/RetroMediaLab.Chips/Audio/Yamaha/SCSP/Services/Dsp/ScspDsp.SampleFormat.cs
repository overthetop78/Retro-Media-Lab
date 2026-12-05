// Copyright 2015 Theo Berkau
// Translated from the audio interpreter in Yabause scspdsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

internal sealed partial class ScspDsp
{
    public static int FloatToInt(ushort floatValue)
    {
        unchecked
        {
            uint signXor = (uint)(((floatValue & 0x8000) << 16) >> 1);
            int exponent = (floatValue >> 11) & 0xF;
            uint result = (uint)floatValue & 0x7FF;
            if (exponent < 12)
                result |= 0x800;

            result = (result << 19) ^ signXor;
            return ((int)result >> (8 + Math.Min(11, exponent))) & 0xFFFFFF;
        }
    }

    public static uint IntToFloat(uint intValue)
    {
        unchecked
        {
            uint shiftedInput = intValue << 8;
            uint signXor = (uint)((int)shiftedInput >> 31);
            int exponent = BitOperations.LeadingZeroCount(((shiftedInput ^ signXor) << 1) | (1u << 19));
            int shift = exponent - (exponent == 12 ? 1 : 0);
            uint result = (uint)((int)shiftedInput >> (19 - shift)) & 0x87FF;
            return result | ((uint)exponent << 11);
        }
    }

}
