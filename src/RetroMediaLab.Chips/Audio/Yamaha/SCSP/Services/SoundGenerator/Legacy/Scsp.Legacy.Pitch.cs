// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static bool UpdateLegacyPhase(ref LegacySlot slot)
    {
        slot.FrequencyCounter = unchecked(slot.FrequencyCounter + slot.FrequencyIncrement);
        if (slot.FrequencyCounter > slot.LoopEnd)
        {
            if (slot.LoopControl != 0)
                slot.FrequencyCounter = slot.LoopStart;
            else
            {
                slot.EnvelopeCounter = LegacyEnvelopeDecayEnd;
                return false;
            }
        }

        return true;
    }

}
