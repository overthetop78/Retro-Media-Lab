namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static void LegacySlotKeyOn(ref LegacySlot slot)
    {
        if (slot.EnvelopePhase == LegacyEnvelopePhase.Release)
        {
            UpdateLegacySampleBase(ref slot);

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
            slot.NextEnvelopeEvent = LegacyEnvelopeStop;
        }
    }

    private void LegacySlotKeyOnOff()
    {
        for (int i = 0; i < SoundSlotCount; i++)
        {
            ref LegacySlot slot = ref _legacySlots[i];
            if (slot.Key != 0)
                LegacySlotKeyOn(ref slot);
            else
                LegacySlotKeyOff(ref slot);
        }
    }

    private static void UpdateLegacySampleBase(ref LegacySlot slot)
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
    }

    private static void UpdateLegacySampleAddressAndPhase(ref LegacySlot slot)
    {
        UpdateLegacySampleBase(ref slot);


        UpdateLegacyPhase(ref slot);
    }

}
