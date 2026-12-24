namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static void LegacyEnvelopeNullNext(ref LegacySlot slot)
    {
    }

    private static void LegacyEnvelopeStop(ref LegacySlot slot)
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
        slot.NextEnvelopeEvent = LegacyEnvelopeStop;
    }

    private static void LegacyAttackNext(ref LegacySlot slot)
    {
        slot.EnvelopeCounter = LegacyEnvelopeDecayStart;
        slot.EnvelopeStep = LegacyEnvelopeStep.Decay;
        slot.EnvelopeCompare = slot.SustainLevel;
        slot.EnvelopePhase = LegacyEnvelopePhase.Decay;
        slot.NextEnvelopeEvent = LegacyDecayNext;
    }

    private static int GetLegacyRate(in LegacyRatePointer pointer, int index)
        => pointer.Table is { } rates ? rates[pointer.Offset + index] : 0;

    private static void LegacySlotRefreshEnvelopeIncrement(ref LegacySlot slot, uint adsrMask)
    {
        int index = slot.KeyRateScale == LegacyKeyScaleDisabled
            ? 0
            : (14 - slot.FrequencyShift) >> (int)slot.KeyRateScale;
        if ((adsrMask & 1) != 0)
            slot.AttackIncrement = GetLegacyRate(in slot.AttackRatePointer, index);
        if ((adsrMask & 2) != 0)
            slot.DecayIncrement = GetLegacyRate(in slot.DecayRatePointer, index);
        if ((adsrMask & 4) != 0)
            slot.SustainIncrement = GetLegacyRate(in slot.SustainRatePointer, index);
        if ((adsrMask & 8) != 0)
            slot.ReleaseIncrement = GetLegacyRate(in slot.ReleaseRatePointer, index);
    }

    private void GetLegacyEnvelope(ref LegacySlot slot)
    {
        slot.Envelope = _legacyEnvelope[slot.EnvelopeCounter >> LegacyEnvelopeFractionBits] * slot.TotalLevel / LegacyTotalLevelUnit;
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
