namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void ResetLegacySlots()
    {
        for (int i = 0; i < SoundSlotCount; i++)
        {
            _legacySlots[i] = new LegacySlot
            {
                EnvelopeCounter = LegacyEnvelopeDecayEnd,
                EnvelopePhase = LegacyEnvelopePhase.Release,
                DirectLevelRight = 31,
                DirectLevelLeft = 31,
                EffectLevelRight = 31,
                EffectLevelLeft = 31,
                LfoFrequencyWave = _legacyLfoSawFrequency,
                LfoEnvelopeWave = _legacyLfoSawEnvelope,
            };
        }

        if (Engine == ScspEngine.Legacy)
        {
            for (uint slotIndex = 0; slotIndex < SoundSlotCount; slotIndex++)
                for (uint offset = 0; offset < SoundSlotRegisterBytes; offset += sizeof(ushort))
                    WriteLegacySlotWord(slotIndex, slotIndex * SoundSlotRegisterBytes + offset, 0);
        }
    }
}
