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
    private void UpdateScsp2SlotEnvelope(ref Scsp2Slot slot)
    {
        int shift = (15 - slot.OctaveShift) >> slot.KeyRateShift;
        slot.SustainStep = slot.Sustain == 0 ? 0 : _scsp2DecayRate[(slot.Sustain << 1) + shift];
        slot.DecayStep = slot.Decay == 0 ? 0 : _scsp2DecayRate[(slot.Decay << 1) + shift];
        slot.AttackStep = slot.Attack == 0 ? 0 : _scsp2AttackRate[(slot.Attack << 1) + shift];
        slot.ReleaseStep = slot.Release == 0 ? 0 : _scsp2DecayRate[(slot.Release << 1) + shift];
    }

}
