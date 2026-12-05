// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{

    private static bool UpdateLegacyPhaseLfo(ref LegacySlot slot)
    {
        int modulation = (slot.LfoFrequencyWave![(slot.LfoCounter >> LegacyLfoFractionBits) & LegacyLfoMask] <<
            (slot.LfoFrequencySensitivity - 7)) >> (slot.FrequencyShift + 1);
        slot.FrequencyCounter = unchecked(slot.FrequencyCounter + (uint)modulation);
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

    private void GetLegacyEnvelopeLfo(ref LegacySlot slot)
    {
        slot.Envelope = (_legacyEnvelope[slot.EnvelopeCounter >> LegacyEnvelopeFractionBits] * slot.TotalLevel / 1024) -
            (slot.LfoEnvelopeWave![(slot.LfoCounter >> LegacyLfoFractionBits) & LegacyLfoMask] >> slot.LfoEnvelopeSensitivity);
    }

}
