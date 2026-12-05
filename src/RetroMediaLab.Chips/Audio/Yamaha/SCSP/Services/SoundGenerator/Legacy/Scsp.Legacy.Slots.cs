// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static void LegacySlotKeyOn(ref LegacySlot slot)
    {
        if (slot.EnvelopePhase == LegacyEnvelopePhase.Release)
        {
            if (slot.Pcm8Bit != 0)
            {
                slot.SampleByteBase = slot.StartAddress;
                if (slot.StartAddress + (slot.LoopEnd >> LegacyFrequencyFractionBits) > LegacyRamMask)
                    slot.LoopEnd = (LegacyRamMask - slot.StartAddress) << LegacyFrequencyFractionBits;
            }
            else
            {
                slot.SampleWordBase = slot.StartAddress & ~1u;
                if (slot.StartAddress + (slot.LoopEnd >> (LegacyFrequencyFractionBits - 1)) > LegacyRamMask)
                    slot.LoopEnd = (LegacyRamMask - slot.StartAddress) << (LegacyFrequencyFractionBits - 1);
            }

            slot.FrequencyCounter = 0;
            slot.EnvelopeCounter = LegacyEnvelopeAttackStart;
            slot.Envelope = 0;
            slot.EnvelopeStep = LegacyEnvelopeStep.Attack;
            slot.EnvelopePhase = LegacyEnvelopePhase.Attack;
            slot.EnvelopeCompare = LegacyEnvelopeAttackEnd;
            slot.NextEnvelopeEvent = LegacyAttackNext;
        }
    }

    private static void LegacySlotKeyOff(ref LegacySlot slot)
    {
        if (slot.EnvelopePhase != LegacyEnvelopePhase.Release)
        {
            if (slot.EnvelopePhase == LegacyEnvelopePhase.Attack)
                slot.EnvelopeCounter = LegacyEnvelopeDecayEnd - slot.EnvelopeCounter;
            slot.EnvelopeStep = LegacyEnvelopeStep.Release;
            slot.EnvelopeCompare = LegacyEnvelopeDecayEnd;
            slot.EnvelopePhase = LegacyEnvelopePhase.Release;
            slot.NextEnvelopeEvent = LegacyReleaseNext;
        }
    }

    private void LegacySlotKeyOnOff()
    {
        for (int i = 0; i < 32; i++)
        {
            ref LegacySlot slot = ref _legacySlots[i];
            if (slot.Key != 0)
                LegacySlotKeyOn(ref slot);
            else
                LegacySlotKeyOff(ref slot);
        }
    }

    private static void LegacySlotUpdateKeyOn(ref LegacySlot slot)
    {
        if (slot.Pcm8Bit != 0)
        {
            slot.SampleByteBase = slot.StartAddress;
            if (slot.StartAddress + (slot.LoopEnd >> LegacyFrequencyFractionBits) > LegacyRamMask)
                slot.LoopEnd = (LegacyRamMask - slot.StartAddress) << LegacyFrequencyFractionBits;
        }
        else
        {
            slot.SampleWordBase = slot.StartAddress & ~1u;
            if (slot.StartAddress + (slot.LoopEnd >> (LegacyFrequencyFractionBits - 1)) > LegacyRamMask)
                slot.LoopEnd = (LegacyRamMask - slot.StartAddress) << (LegacyFrequencyFractionBits - 1);
        }

        slot.FrequencyCounter = unchecked(slot.FrequencyCounter + slot.FrequencyIncrement);
        if (slot.FrequencyCounter > slot.LoopEnd)
        {
            if (slot.LoopControl != 0)
                slot.FrequencyCounter = slot.LoopStart;
            else
                slot.EnvelopeCounter = LegacyEnvelopeDecayEnd;
        }
    }

}
