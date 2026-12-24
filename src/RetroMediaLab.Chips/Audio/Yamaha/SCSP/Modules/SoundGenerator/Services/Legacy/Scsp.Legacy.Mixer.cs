using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private int GetLegacyOutput8(ref LegacySlot slot)
    {
        // Mednafen scsp.inc, RunSample: select the byte lane after forming the address.
        uint address = (slot.SampleByteBase + (slot.FrequencyCounter >> LegacyFrequencyFractionBits)) & 0xFFFFF;
        return address < _soundRam.Length ? unchecked((sbyte)ReadByteWordSwapped(_soundRam, address)) : 0;
    }

    private int GetLegacyOutput16(ref LegacySlot slot)
    {
        uint offset = (slot.FrequencyCounter >> LegacyFrequencyFractionBits) * 2;
        uint address = (slot.SampleWordBase + offset) & 0xFFFFF;
        return address < _soundRam.Length ? BitConverter.ToInt16(_soundRam.AsSpan((int)address, sizeof(short))) : 0;
    }

    private static void MixLegacySlotNull(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            chip.GetLegacyEnvelope(ref slot);
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlotENull(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFNull(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            chip.GetLegacyEnvelope(ref slot);
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFENull(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlot8BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            // env = [0..0x3FF] - slot->tl
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            // don't waste time if no sound...
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
            }
            // calculate new frequency (phase) counter and enveloppe counter
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlot8BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlot8BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlotE8BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotE8BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotE8BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF8BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF8BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF8BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE8BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE8BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE8BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput8(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> (slot.DirectLevelLeft - 8);
                right[position] += sample >> (slot.DirectLevelRight - 8);
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlot16BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
            }
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlot16BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlot16BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        int position = 0;
        for (; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhase(ref slot)) goto Done;
            if (!UpdateLegacyEnvelope(ref slot)) goto Done;
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement * (uint)position);
    }

    private static void MixLegacySlotE16BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotE16BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotE16BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF16BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF16BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotF16BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE16BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE16BitR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    private static void MixLegacySlotFE16BitLR(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelopeLfo(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
                right[position] += sample >> slot.DirectLevelRight;
            }
            if (!UpdateLegacyPhaseLfo(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
            slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoIncrement);
        }
    }

    public void UpdateLegacySamples(Span<int> left, Span<int> right, int length)
    {
        for (int i = 0; i < SoundSlotCount; i++)
        {
            ref LegacySlot slot = ref _legacySlots[i];
            if (slot.EnvelopeCounter >= LegacyEnvelopeDecayEnd)
                continue;

            if (slot.SoundSourceControl != 0)
            {
                LegacySlotUpdates[slot.LfoFrequencySensitivity == 31 ? 0 : 1,
                    slot.LfoEnvelopeSensitivity == 31 ? 0 : 1, 0, 0, 0](this, ref slot, left, right, length);
                continue;
            }

            bool useEffectLevels = slot.DirectLevelLeft == 31 && slot.DirectLevelRight == 31;
            byte leftLevel = useEffectLevels ? slot.EffectLevelLeft : slot.DirectLevelLeft;
            byte rightLevel = useEffectLevels ? slot.EffectLevelRight : slot.DirectLevelRight;
            LegacySlotUpdate update = LegacySlotUpdates[slot.LfoFrequencySensitivity == 31 ? 0 : 1,
                slot.LfoEnvelopeSensitivity == 31 ? 0 : 1,
                slot.Pcm8Bit == 0 ? 1 : 0,
                leftLevel == 31 ? 0 : 1,
                rightLevel == 31 ? 0 : 1];

            if (useEffectLevels)
            {
                slot.DirectLevelLeft = leftLevel;
                slot.DirectLevelRight = rightLevel;
                try
                {
                    update(this, ref slot, left, right, length);
                }
                finally
                {
                    slot.DirectLevelLeft = 31;
                    slot.DirectLevelRight = 31;
                }
            }
            else
                update(this, ref slot, left, right, length);
        }

        MixExternalBlock(left[..length], right[..length]);
        ApplySoundMasterVolume(left[..length], right[..length]);
    }

}
