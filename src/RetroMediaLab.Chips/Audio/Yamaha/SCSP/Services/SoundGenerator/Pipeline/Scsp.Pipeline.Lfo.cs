// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly sbyte[] _plfoSawTable = new sbyte[256];

    private readonly sbyte[] _plfoSquareTable = new sbyte[256];

    private readonly sbyte[] _plfoTriTable = new sbyte[256];

    private readonly sbyte[] _plfoNoiseTable = new sbyte[256];

    private readonly byte[] _alfoSawTable = new byte[256];

    private readonly byte[] _alfoSquareTable = new byte[256];

    private readonly byte[] _alfoTriTable = new byte[256];

    private readonly byte[] _alfoNoiseTable = new byte[256];

    private void FillPlfoTables()
    {
        unchecked
        {
            int i;

            for (i = 0; i < 256; i++)
            {
                if (i < 128)
                    _plfoSawTable[i] = (sbyte)(i);
                else
                    _plfoSawTable[i] = (sbyte)(-256 + i);
            }

            for (i = 0; i < 256; i++)
            {
                if (i < 128)
                    _plfoSquareTable[i] = (sbyte)(127);
                else
                    _plfoSquareTable[i] = (sbyte)(-128);
            }

            for (i = 0; i < 256; i++)
            {
                if (i < 64)
                    _plfoTriTable[i] = (sbyte)(i * 2);
                else if (i < 192)
                    _plfoTriTable[i] = (sbyte)(255 - (i * 2));
                else
                    _plfoTriTable[i] = (sbyte)((i * 2) - 512);
            }

            for (i = 0; i < 256; i++)
            {
                _plfoNoiseTable[i] = (sbyte)(_registers.NextRandom() & 0xff);
            }
        }
    }

    private void FillAlfoTables()
    {
        unchecked
        {
            int i;

            for (i = 0; i < 256; i++)
            {
                _alfoSawTable[i] = (byte)(i);
            }

            for (i = 0; i < 256; i++)
            {
                if (i < 128)
                    _alfoSquareTable[i] = (byte)(0);
                else
                    _alfoSquareTable[i] = (byte)(0xff);
            }

            for (i = 0; i < 256; i++)
            {
                if (i < 128)
                    _alfoTriTable[i] = (byte)(i * 2);
                else
                    _alfoTriTable[i] = (byte)(255 - (i * 2));
            }

            for (i = 0; i < 256; i++)
            {
                _alfoNoiseTable[i] = (byte)(_registers.NextRandom() & 0xff);
            }
        }
    }

}
