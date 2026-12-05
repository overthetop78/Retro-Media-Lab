// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private delegate void LegacySlotUpdate(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length);

    // Frequency modulation, envelope modulation, sample width, left, right.
    private static readonly LegacySlotUpdate[,,,,] LegacySlotUpdates =
    {
        {
            {
                {
                    { MixLegacySlotNull, MixLegacySlot8BitR },
                    { MixLegacySlot8BitL, MixLegacySlot8BitLR },
                },
                {
                    { MixLegacySlotNull, MixLegacySlot16BitR },
                    { MixLegacySlot16BitL, MixLegacySlot16BitLR },
                },
            },
            {
                {
                    { MixLegacySlotNull, MixLegacySlotE8BitR },
                    { MixLegacySlotE8BitL, MixLegacySlotE8BitLR },
                },
                {
                    { MixLegacySlotNull, MixLegacySlotE16BitR },
                    { MixLegacySlotE16BitL, MixLegacySlotE16BitLR },
                },
            },
        },
        {
            {
                {
                    { MixLegacySlotNull, MixLegacySlotF8BitR },
                    { MixLegacySlotF8BitL, MixLegacySlotF8BitLR },
                },
                {
                    { MixLegacySlotNull, MixLegacySlotF16BitR },
                    { MixLegacySlotF16BitL, MixLegacySlotF16BitLR },
                },
            },
            {
                {
                    { MixLegacySlotNull, MixLegacySlotFE8BitR },
                    { MixLegacySlotFE8BitL, MixLegacySlotFE8BitLR },
                },
                {
                    { MixLegacySlotNull, MixLegacySlotFE16BitR },
                    { MixLegacySlotFE16BitL, MixLegacySlotFE16BitLR },
                },
            },
        },
    };

    private int GetLegacyOutput8(ref LegacySlot slot)
    {
        // Mednafen scsp.inc, RunSample: select the byte lane after forming the address.
        uint address = (slot.SampleByteBase + (slot.FrequencyCounter >> LegacyFrequencyFractionBits)) & 0xFFFFF;
        return address < _soundRam.Length ? unchecked((sbyte)T2ReadByte(_soundRam, address)) : 0;
    }

    private int GetLegacyOutput16(ref LegacySlot slot)
    {
        uint offset = (slot.FrequencyCounter >> LegacyFrequencyFractionBits) * 2;
        return BitConverter.ToInt16(_soundRam.AsSpan((int)(slot.SampleWordBase + offset)));
    }

    private static void MixLegacySlotNull(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
        {
            chip.GetLegacyEnvelope(ref slot);
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
    }

    private static void MixLegacySlot8BitL(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length)
    {
        for (int position = 0; position < length; position++)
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
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
    }

    private static void MixLegacySlot8BitR(Scsp chip, ref LegacySlot slot,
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
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
    }

    private static void MixLegacySlot8BitLR(Scsp chip, ref LegacySlot slot,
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
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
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
        for (int position = 0; position < length; position++)
        {
            int sample = chip.GetLegacyOutput16(ref slot);
            chip.GetLegacyEnvelope(ref slot);
            if (sample != 0 && slot.Envelope > 0)
            {
                sample *= slot.Envelope;
                left[position] += sample >> slot.DirectLevelLeft;
            }
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
    }

    private static void MixLegacySlot16BitR(Scsp chip, ref LegacySlot slot,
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
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
    }

    private static void MixLegacySlot16BitLR(Scsp chip, ref LegacySlot slot,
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
            if (!UpdateLegacyPhase(ref slot)) return;
            if (!UpdateLegacyEnvelope(ref slot)) return;
        }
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

    private void UpdateLegacySamples(Span<int> left, Span<int> right, int length)
    {
        for (int i = 0; i < 32; i++)
        {
            ref LegacySlot slot = ref _legacySlots[i];
            if (slot.EnvelopeCounter >= LegacyEnvelopeDecayEnd)
                continue;

            if (slot.SoundSourceControl != 0)
            {
                for (int position = 0; position < length; position++)
                {
                    slot.FrequencyCounter = unchecked(slot.FrequencyCounter + slot.FrequencyIncrement);
                    if (slot.FrequencyCounter > slot.LoopEnd)
                    {
                        if (slot.LoopControl != 0)
                            slot.FrequencyCounter = slot.LoopStart;
                        else
                        {
                            slot.EnvelopeCounter = LegacyEnvelopeDecayEnd;
                            break;
                        }
                    }
                }

                continue;
            }

            if (slot.DirectLevelLeft == 31 && slot.DirectLevelRight == 31)
            {
                slot.DirectLevelLeft = slot.EffectLevelLeft;
                slot.DirectLevelRight = slot.EffectLevelRight;
            }

            LegacySlotUpdates[slot.LfoFrequencySensitivity == 31 ? 0 : 1,
                slot.LfoEnvelopeSensitivity == 31 ? 0 : 1,
                slot.Pcm8Bit == 0 ? 1 : 0,
                slot.DirectLevelLeft == 31 ? 0 : 1,
                slot.DirectLevelRight == 31 ? 0 : 1](this, ref slot, left, right, length);
        }

        if (_cddaBytesLeft > 0)
        {
            int bufferLength;
            if (length > _cddaBytesLeft / 4)
                bufferLength = _cddaBytesLeft / 4;
            else
                bufferLength = length;

            int position = 0;
            while (position < bufferLength)
            {
                int pendingStart = _cddaNextIn - _cddaBytesLeft;
                int bufferOffset = pendingStart < 0 ? pendingStart + _cdda.Length : pendingStart;
                int blockLength = bufferLength - position;
                if (blockLength > (_cdda.Length - bufferOffset) / 4)
                    blockLength = (_cdda.Length - bufferOffset) / 4;
                int target = position + blockLength;

                for (; position < target; position++, bufferOffset += 4)
                {
                    int sample = unchecked((short)((_cdda[bufferOffset + 1] << 8) | _cdda[bufferOffset]));
                    if (sample != 0)
                        left[position] += sample;

                    sample = unchecked((short)((_cdda[bufferOffset + 3] << 8) | _cdda[bufferOffset + 2]));
                    if (sample != 0)
                        right[position] += sample;
                }

                _cddaBytesLeft -= blockLength * 4;
            }
        }
    }

}
