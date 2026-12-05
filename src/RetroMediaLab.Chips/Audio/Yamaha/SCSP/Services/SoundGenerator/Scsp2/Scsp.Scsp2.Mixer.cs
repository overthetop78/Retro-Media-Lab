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
    // scsp2.c, ScspGenerateAudio.
    private void GenerateScsp2Audio(Span<int> left, Span<int> right)
    {
        int samples = left.Length;
        left.Clear();
        right.Clear();
        for (int i = 0; i < _scsp2Slots.Length; i++)
        {
            ref Scsp2Slot slot = ref _scsp2Slots[i];
            if (slot.Envelope < Scsp2DecayEnd)
                slot.Generate(this, ref slot, left, right);
        }

        if (_scsp2CddaNextOut != _scsp2CddaNextIn * Scsp2CddaSectorSize)
        {
            if (_scsp2CddaDelay > 0)
            {
                if (samples > _scsp2CddaDelay)
                {
                    samples -= _scsp2CddaDelay;
                    _scsp2CddaDelay = 0;
                }
                else
                {
                    _scsp2CddaDelay -= samples;
                    samples = 0;
                }
            }
            if (_scsp2CddaDelay == 0)
                GenerateScsp2Cdda(left, right, samples);
        }
        if (_scsp2CddaNextOut == _scsp2CddaNextIn * Scsp2CddaSectorSize)
            _scsp2CddaDelay = Scsp2CddaDelaySamples;
    }

    // scsp2.c, ScspGenerateAudioForCDDA.
    private void GenerateScsp2Cdda(Span<int> left, Span<int> right, int samples)
    {
        int output = 0;
        while (samples > 0)
        {
            int nextOut = _scsp2CddaNextOut;
            int pending = _scsp2CddaNextIn * Scsp2CddaSectorSize - nextOut;
            int bytesLeft = pending < 0 ? _scsp2Cdda.Length - nextOut : pending;
            int count = Math.Min(samples, bytesLeft / 4);
            if (count == 0)
                break;

            int end = nextOut + count * 4;
            for (int i = nextOut; i < end; i += 4, output++)
            {
                left[output] += unchecked((short)((_scsp2Cdda[i + 1] << 8) | _scsp2Cdda[i]));
                right[output] += unchecked((short)((_scsp2Cdda[i + 3] << 8) | _scsp2Cdda[i + 2]));
            }

            _scsp2CddaNextOut = end >= _scsp2Cdda.Length ? 0 : end;
            samples -= count;
        }
    }

}
