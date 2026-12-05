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
    private void UpdateScsp2SlotAddress(ref Scsp2Slot slot)
    {
        if (slot.Pcm8)
            slot.Start &= ~1u;
        slot.Start &= SoundCpuRamMask;
        slot.SampleBase = slot.Start;
        uint maxSamples = SoundCpuRamMask - slot.Start;
        if (slot.Pcm8)
            maxSamples >>= 1;
        slot.LoopStart = Math.Min(slot.LoopStart, maxSamples);
        slot.LoopEnd = Math.Min(slot.LoopEnd, maxSamples);
        slot.ShiftedLoopStart = slot.LoopStart << Scsp2FractionBits;
        slot.ShiftedLoopEnd = ((slot.LoopEnd + 1) << Scsp2FractionBits) - 1;
        slot.ShiftedLoopLength = unchecked(slot.ShiftedLoopEnd - slot.ShiftedLoopStart + 1);
    }

}
