// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static void LegacyEnvelopeNullNext(ref LegacySlot slot)
    {
    }

    private static void LegacyReleaseNext(ref LegacySlot slot)
    {
        slot.EnvelopeCounter = LegacyEnvelopeDecayEnd;
        slot.EnvelopeStep = LegacyEnvelopeStep.None;
        slot.EnvelopeCompare = LegacyEnvelopeDecayEnd + 1;
        slot.NextEnvelopeEvent = LegacyEnvelopeNullNext;
    }

    private static void LegacySustainNext(ref LegacySlot slot)
    {
        slot.EnvelopeCounter = LegacyEnvelopeDecayEnd;
        slot.EnvelopeStep = LegacyEnvelopeStep.None;
        slot.EnvelopeCompare = LegacyEnvelopeDecayEnd + 1;
        slot.NextEnvelopeEvent = LegacyEnvelopeNullNext;
    }

    private static void LegacyDecayNext(ref LegacySlot slot)
    {
        slot.EnvelopeCounter = slot.SustainLevel;
        slot.EnvelopeStep = LegacyEnvelopeStep.Sustain;
        slot.EnvelopeCompare = LegacyEnvelopeDecayEnd;
        slot.EnvelopePhase = LegacyEnvelopePhase.Sustain;
        slot.NextEnvelopeEvent = LegacySustainNext;
    }

    private static void LegacyAttackNext(ref LegacySlot slot)
    {
        slot.EnvelopeCounter = LegacyEnvelopeDecayStart;
        slot.EnvelopeStep = LegacyEnvelopeStep.Decay;
        slot.EnvelopeCompare = slot.SustainLevel;
        slot.EnvelopePhase = LegacyEnvelopePhase.Decay;
        slot.NextEnvelopeEvent = LegacyDecayNext;
    }

    private static void LegacySlotRefreshEnvelopeIncrement(ref LegacySlot slot, uint adsrMask)
    {
        int index = (14 - slot.FrequencyShift) >> (int)slot.KeyRateScale;
        if (slot.AttackRatePointer.Table is { } attackRates && (adsrMask & 1) != 0)
            slot.AttackIncrement = attackRates[slot.AttackRatePointer.Offset + index];
        if (slot.DecayRatePointer.Table is { } decayRates && (adsrMask & 2) != 0)
            slot.DecayIncrement = decayRates[slot.DecayRatePointer.Offset + index];
        if (slot.SustainRatePointer.Table is { } sustainRates && (adsrMask & 4) != 0)
            slot.SustainIncrement = sustainRates[slot.SustainRatePointer.Offset + index];
        if (slot.ReleaseRatePointer.Table is { } releaseRates && (adsrMask & 8) != 0)
            slot.ReleaseIncrement = releaseRates[slot.ReleaseRatePointer.Offset + index];
    }

    private void GetLegacyEnvelope(ref LegacySlot slot)
    {
        slot.Envelope = _legacyEnvelope[slot.EnvelopeCounter >> LegacyEnvelopeFractionBits] * slot.TotalLevel / 1024;
    }

    private static bool UpdateLegacyEnvelope(ref LegacySlot slot)
    {
        switch (slot.EnvelopeStep)
        {
            case LegacyEnvelopeStep.Attack: slot.EnvelopeCounter += slot.AttackIncrement; break;
            case LegacyEnvelopeStep.Decay: slot.EnvelopeCounter += slot.DecayIncrement; break;
            case LegacyEnvelopeStep.Sustain: slot.EnvelopeCounter += slot.SustainIncrement; break;
            case LegacyEnvelopeStep.Release: slot.EnvelopeCounter += slot.ReleaseIncrement; break;
        }

        if (slot.EnvelopeCounter >= slot.EnvelopeCompare)
        {
            slot.NextEnvelopeEvent!(ref slot);
            if (slot.EnvelopeCounter >= LegacyEnvelopeDecayEnd)
                return false;
        }

        return true;
    }

}
