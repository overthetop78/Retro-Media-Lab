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
    private void ResetScsp2Slots()
    {
        for (int i = 0; i < _scsp2Slots.Length; i++)
            _scsp2Slots[i] = new Scsp2Slot
            {
                Generate = GenerateNull,
                Envelope = Scsp2DecayEnd,
                LeftShift = 31,
                RightShift = 31,
            };
    }

    private void ApplyScsp2Keys()
    {
        for (int i = 0; i < _scsp2Slots.Length; i++)
        {
            ref Scsp2Slot slot = ref _scsp2Slots[i];
            if (slot.Key)
            {
                if (slot.Phase != Scsp2EnvelopePhase.Release)
                    continue;
                UpdateScsp2SlotAddress(ref slot);
                slot.Address = 0;
                slot.Phase = Scsp2EnvelopePhase.Attack;
                slot.Envelope = 0;
                slot.EnvelopeStep = slot.AttackStep;
                slot.EnvelopeTarget = Scsp2DecayStart - 1;
            }
            else if (slot.Phase != Scsp2EnvelopePhase.Release)
            {
                if (slot.Phase == Scsp2EnvelopePhase.Attack)
                    slot.Envelope = Scsp2DecayEnd - slot.Envelope;
                slot.Phase = Scsp2EnvelopePhase.Release;
                slot.EnvelopeStep = slot.ReleaseStep;
                slot.EnvelopeTarget = Scsp2DecayEnd;
            }
        }
    }

    private static void UpdateScsp2SlotFunction(ref Scsp2Slot slot)
    {
        if (slot.Source != 0)
            slot.Generate = Scsp2AudioGenerators[0, 0, 0, 0, 0];
        else
            slot.Generate = Scsp2AudioGenerators[slot.FrequencyShift >= 0 ? 1 : 0,
                slot.AmplitudeShift >= 0 ? 1 : 0, slot.Pcm8 ? 0 : 1,
                slot.LeftShift != 31 ? 1 : 0, slot.RightShift != 31 ? 1 : 0];
    }

}
