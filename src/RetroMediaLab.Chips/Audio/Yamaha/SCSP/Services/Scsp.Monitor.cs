// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void UpdateMonitor()
    {
        if (_useNewScsp)
        {
            ref var slot = ref _slots[_monitorSlot];
            _callAddress = slot.State.SampleOffset >> 5;
            _envelopePhase = (int)slot.State.Envelope;
            _envelopeLevel = slot.State.Attenuation >> 5;
        }
        else
        {
            ref LegacySlot slot = ref _legacySlots[_monitorSlot];
            _callAddress = (int)(((slot.FrequencyCounter >> (LegacyFrequencyFractionBits + 12)) & 0xF) << 7);
            _envelopePhase = (int)slot.EnvelopePhase;
            _envelopeLevel = 0x1F - (slot.Envelope >> (10 - 5));
        }
    }

}
