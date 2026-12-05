// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void WriteLegacySlotByte(uint slotIndex, uint address, byte data)
    {
        ref LegacySlot slot = ref _legacySlots[slotIndex];

        _registerRam[address ^ 3] = data;

        switch (address & 0x1F)
        {
            case 0x00: // KX/KB/SBCTL/SSCTL(high bit)
                slot.Key = (byte)((data >> 3) & 1);
                slot.SourceBitControl = (byte)((data >> 1) & 3);
                slot.SoundSourceControl = (byte)((slot.SoundSourceControl & 1) + ((data & 1) << 1));

                if ((data & 0x10) != 0) LegacySlotKeyOnOff();
                return;

            case 0x01: // SSCTL(low bit)/LPCTL/8B/SA(highest 4 bits)
                slot.SoundSourceControl = (byte)((slot.SoundSourceControl & 2) + ((data >> 7) & 1));
                slot.LoopControl = (byte)((data >> 5) & 3);

                slot.Pcm8Bit = (byte)(data & 0x10);
                slot.StartAddress = (uint)((slot.StartAddress & 0x0FFFF) + ((data & 0xF) << 16));
                slot.StartAddress &= LegacyRamMask;

                if (slot.EnvelopeCounter < LegacyEnvelopeDecayEnd) LegacySlotUpdateKeyOn(ref slot);

                return;

            case 0x02: // SA(next highest byte)
                slot.StartAddress = (uint)((slot.StartAddress & 0xF00FF) + (data << 8));
                slot.StartAddress &= LegacyRamMask;

                if (slot.EnvelopeCounter < LegacyEnvelopeDecayEnd) LegacySlotUpdateKeyOn(ref slot);
                return;

            case 0x03: // SA(low byte)
                slot.StartAddress = (uint)((slot.StartAddress & 0xFFF00) + data);
                slot.StartAddress &= LegacyRamMask;

                if (slot.EnvelopeCounter < LegacyEnvelopeDecayEnd) LegacySlotUpdateKeyOn(ref slot);
                return;

            case 0x04: // LSA(high byte)
                slot.LoopStart = (uint)((slot.LoopStart & (0x00FF << LegacyFrequencyFractionBits)) + (data << (8 + LegacyFrequencyFractionBits)));
                return;

            case 0x05: // LSA(low byte)
                slot.LoopStart = (uint)((slot.LoopStart & (0xFF00 << LegacyFrequencyFractionBits)) + (data << LegacyFrequencyFractionBits));
                return;

            case 0x06: // LEA(high byte)
                slot.LoopEnd = (uint)((slot.LoopEnd & (0x00FF << LegacyFrequencyFractionBits)) + (data << (8 + LegacyFrequencyFractionBits)));
                return;

            case 0x07: // LEA(low byte)
                slot.LoopEnd = (uint)((slot.LoopEnd & (0xFF00 << LegacyFrequencyFractionBits)) + (data << LegacyFrequencyFractionBits));
                return;

            case 0x08: // D2R/D1R(highest 3 bits)
                slot.SustainRate = (data >> 3) & 0x1F;
                slot.DecayRate = (slot.DecayRate & 0x03) + ((data & 7) << 2);

                if (slot.SustainRate != 0)
                    slot.SustainRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.SustainRate << 1);
                else
                    slot.SustainRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                if (slot.DecayRate != 0)
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.DecayRate << 1);
                else
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0x2 | 0x4);
                return;

            case 0x09: // D1R(lowest 2 bits)/EGHOLD/AR
                slot.DecayRate = (slot.DecayRate & 0x1C) + ((data >> 6) & 3);
                slot.EnvelopeHold = (byte)(data & 0x20);
                slot.AttackRate = data & 0x1F;

                if (slot.DecayRate != 0)
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.DecayRate << 1);
                else
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                if (slot.AttackRate != 0)
                    slot.AttackRatePointer = new LegacyRatePointer(_legacyAttackRate, slot.AttackRate << 1);
                else
                    slot.AttackRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0x1 | 0x2);
                return;

            case 0x0A: // LPSLNK/KRS/DL(highest 2 bits)
                slot.LoopStartLink = (byte)(data & 0x40);
                slot.KeyRateScale = (uint)((data >> 2) & 0xF);

                if (slot.KeyRateScale == 0xF)
                    slot.KeyRateScale = 4;
                else
                    slot.KeyRateScale >>= 2;

                slot.SustainLevel &= 0xE0 << LegacyEnvelopeFractionBits;
                slot.SustainLevel += (data & 3) << (8 + LegacyEnvelopeFractionBits);
                slot.SustainLevel += LegacyEnvelopeDecayStart; // adjusted for envelope compare (ecmp)

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0xF);
                return;

            case 0x0B: // DL(lowest 3 bits)/RR
                slot.SustainLevel &= 0x300 << LegacyEnvelopeFractionBits;
                slot.SustainLevel += (data & 0xE0) << LegacyEnvelopeFractionBits;
                slot.SustainLevel += LegacyEnvelopeDecayStart; // adjusted for envelope compare (ecmp)
                slot.ReleaseRate = data & 0x1F;

                if (slot.ReleaseRate != 0)
                    slot.ReleaseRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.ReleaseRate << 1);
                else
                    slot.ReleaseRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0x8);
                return;

            case 0x0C: // STWINH/SDIR
                slot.SoundDirect = (byte)(data & 2);
                slot.StackWriteEnable = (byte)(data & 1);
                return;

            case 0x0D: // TL
                slot.TotalLevel = _legacyTotalLevel[(data & 0xFF)];
                return;

            case 0x0E: // MDL/MDXSL(highest 4 bits)
                slot.ModulationLevel = (byte)((data >> 4) & 0xF); // need to adjust for correct shift
                slot.ModulationSourceX = (byte)((slot.ModulationSourceX & 3) + ((data & 0xF) << 2));
                return;

            case 0x0F: // MDXSL(lowest 2 bits)/MDYSL
                slot.ModulationSourceX = (byte)((slot.ModulationSourceX & 0x3C) + ((data >> 6) & 3));
                slot.ModulationSourceY = (byte)(data & 0x3F);
                return;

            case 0x10: // OCT/FNS(highest 2 bits)
                if ((data & 0x40) != 0)
                    slot.FrequencyShift = (byte)(23 - ((data >> 3) & 0xF));
                else
                    slot.FrequencyShift = (byte)(((data >> 3) & 7) ^ 7);

                slot.UnadjustedFrequencyIncrement = (uint)((slot.UnadjustedFrequencyIncrement & 0x7F80) + ((data & 3) << (8 + 7)));
                slot.FrequencyIncrement = (uint)((0x20000 + slot.UnadjustedFrequencyIncrement) >> slot.FrequencyShift);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0xF);
                return;

            case 0x11: // FNS(low byte)
                slot.UnadjustedFrequencyIncrement = (uint)((slot.UnadjustedFrequencyIncrement & 0x18000) + (data << 7));
                slot.FrequencyIncrement = (uint)((0x20000 + slot.UnadjustedFrequencyIncrement) >> slot.FrequencyShift);
                return;

            case 0x12: // LFORE/LFOF/PLFOWS
                if ((data & 0x80) != 0)
                {
                slot.LfoIncrement = -1;
                return;
                }
                else if (slot.LfoIncrement == -1)
                {
                slot.LfoCounter = 0;
                }

                slot.LfoIncrement = _legacyLfoStep[(data >> 2) & 0x1F];

                switch (data & 3)
                {
                case 0:
                    slot.LfoFrequencyWave = _legacyLfoSawFrequency;
                    return;

                case 1:
                    slot.LfoFrequencyWave = _legacyLfoSquareFrequency;
                    return;

                case 2:
                    slot.LfoFrequencyWave = _legacyLfoTriangleFrequency;
                    return;

                case 3:
                    slot.LfoFrequencyWave = _legacyLfoNoiseFrequency;
                    return;
                }
                return;

            case 0x13: // PLFOS/ALFOWS/ALFOS
                if (((data >> 5) & 7) != 0)
                    slot.LfoFrequencySensitivity = (byte)(((data >> 5) & 7) + 7);
                else
                    slot.LfoFrequencySensitivity = 31;

                if ((data & 7) != 0)
                    slot.LfoEnvelopeSensitivity = (byte)(((data & 7) ^ 7) + 4);
                else
                    slot.LfoEnvelopeSensitivity = 31;

                switch ((data >> 3) & 3)
                {
                case 0:
                    slot.LfoEnvelopeWave = _legacyLfoSawEnvelope;
                    return;

                case 1:
                    slot.LfoEnvelopeWave = _legacyLfoSquareEnvelope;
                    return;

                case 2:
                    slot.LfoEnvelopeWave = _legacyLfoTriangleEnvelope;
                    return;

                case 3:
                    slot.LfoEnvelopeWave = _legacyLfoNoiseEnvelope;
                    break;
                }
                return;

            case 0x15: // ISEL/OMXL
                if ((data & 7) != 0)
                    slot.InputMixLevel = (byte)(((data & 7) ^ 7) + 10);
                else
                    slot.InputMixLevel = 31;
                return;

            case 0x16: // DISDL/DIPAN
                if ((data & 0xE0) != 0)
                {
                // adjusted for envelope calculation
                // some inaccuracy in panning though...
                slot.DirectLevelRight = slot.DirectLevelLeft = (byte)((((data >> 5) & 7) ^ 7) + 10);
                if ((data & 0x10) != 0)
                {
                    // Panning Left
                    if ((data & 0xF) == 0xF)
                        slot.DirectLevelRight = 31;
                    else
                        slot.DirectLevelRight = (byte)(slot.DirectLevelRight + ((data >> 1) & 7));
                }
                else
                {
                    // Panning Right
                    if ((data & 0xF) == 0xF)
                        slot.DirectLevelLeft = 31;
                    else
                        slot.DirectLevelLeft = (byte)(slot.DirectLevelLeft + ((data >> 1) & 7));
                }
                }
                else
                {
                slot.DirectLevelRight = slot.DirectLevelLeft = (byte)(31); // muted
                }
                return;

            case 0x17: // EFSDL/EFPAN
                if ((data & 0xE0) != 0)
                {
                slot.EffectLevelRight = slot.EffectLevelLeft = (byte)((((data >> 5) & 7) ^ 7) + 10);
                if ((data & 0x10) != 0)
                {
                    // Panning Left
                    if ((data & 0xF) == 0xF)
                        slot.EffectLevelRight = 31;
                    else
                        slot.EffectLevelRight = (byte)(slot.EffectLevelRight + ((data >> 1) & 7));
                }
                else
                {
                    // Panning Right
                    if ((data & 0xF) == 0xF)
                        slot.EffectLevelLeft = 31;
                    else
                        slot.EffectLevelLeft = (byte)(slot.EffectLevelLeft + ((data >> 1) & 7));
                }
                }
                else
                {
                slot.EffectLevelRight = slot.EffectLevelLeft = (byte)(31); // muted
                }
                return;
        }
    }

    private void WriteLegacySlotWord(uint slotIndex, uint address, ushort data)
    {
        ref LegacySlot slot = ref _legacySlots[slotIndex];

        BitConverter.TryWriteBytes(_registerRam.AsSpan((int)(address ^ 2)), data);

        switch (address & 0x1E)
        {
            case 0x00: // KYONEX/KYONB/SBCTL/SSCTL/LPCTL/PCM8B/SA(highest 4 bits)
                slot.Key = (byte)((data >> 11) & 1);
                slot.SourceBitControl = (byte)((data >> 9) & 3);
                slot.SoundSourceControl = (byte)((data >> 7) & 3);
                slot.LoopControl = (byte)((data >> 5) & 3);

                slot.Pcm8Bit = (byte)(data & 0x10);
                slot.StartAddress = (slot.StartAddress & 0x0FFFFu) | (((uint)data & 0xFu) << 16);
                slot.StartAddress &= LegacyRamMask;

                if (slot.EnvelopeCounter < LegacyEnvelopeDecayEnd)
                    LegacySlotUpdateKeyOn(ref slot);

                if ((data & 0x1000) != 0)
                    LegacySlotKeyOnOff();
                return;

            case 0x02: // SA(low word)
                slot.StartAddress = (uint)((slot.StartAddress & 0xF0000) | data);
                slot.StartAddress &= LegacyRamMask;

                if (slot.EnvelopeCounter < LegacyEnvelopeDecayEnd)
                    LegacySlotUpdateKeyOn(ref slot);
                return;

            case 0x04: // LSA
                slot.LoopStart = (uint)(data << LegacyFrequencyFractionBits);
                return;

            case 0x06: // LEA
                slot.LoopEnd = (uint)(data << LegacyFrequencyFractionBits);
                return;

            case 0x08: // D2R/D1R/EGHOLD/AR
                slot.SustainRate = (data >> 11) & 0x1F;
                slot.DecayRate = (data >> 6) & 0x1F;
                slot.EnvelopeHold = (byte)(data & 0x20);
                slot.AttackRate = data & 0x1F;

                if (slot.SustainRate != 0)
                    slot.SustainRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.SustainRate << 1);
                else
                    slot.SustainRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                if (slot.DecayRate != 0)
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.DecayRate << 1);
                else
                    slot.DecayRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                if (slot.AttackRate != 0)
                    slot.AttackRatePointer = new LegacyRatePointer(_legacyAttackRate, slot.AttackRate << 1);
                else
                    slot.AttackRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0x1 | 0x2 | 0x4);
                return;

            case 0x0A: // LPSLNK/KRS/DL/RR
                slot.LoopStartLink = (byte)((data >> 8) & 0x40);
                slot.KeyRateScale = (uint)((data >> 10) & 0xF);

                if (slot.KeyRateScale == 0xF)
                    slot.KeyRateScale = 4;
                else
                    slot.KeyRateScale >>= 2;

                slot.SustainLevel = ((data & 0x3E0) << LegacyEnvelopeFractionBits) + LegacyEnvelopeDecayStart; // adjusted for envelope compare (ecmp)
                slot.ReleaseRate = data & 0x1F;

                if (slot.ReleaseRate != 0)
                    slot.ReleaseRatePointer = new LegacyRatePointer(_legacyDecayRate, slot.ReleaseRate << 1);
                else
                    slot.ReleaseRatePointer = new LegacyRatePointer(_legacyNullRate, 0);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0xF);
                return;

            case 0x0C: // STWINH/SDIR
                slot.SoundDirect = (byte)((data >> 8) & 2);
                slot.StackWriteEnable = (byte)((data >> 8) & 1);
                slot.TotalLevel = _legacyTotalLevel[(data & 0xFF)];
                return;

            case 0x0E: // MDL/MDXSL/MDYSL
                slot.ModulationLevel = (byte)((data >> 12) & 0xF); // need to adjust for correct shift
                slot.ModulationSourceX = (byte)((data >> 6) & 0x3F);
                slot.ModulationSourceY = (byte)(data & 0x3F);
                return;

            case 0x10: // OCT/FNS
                if ((data & 0x4000) != 0)
                    slot.FrequencyShift = (byte)(23 - ((data >> 11) & 0xF));
                else
                    slot.FrequencyShift = (byte)((((data >> 11) & 7) ^ 7));

                slot.FrequencyIncrement = (uint)(((0x400 + (data & 0x3FF)) << 7) >> slot.FrequencyShift);

                LegacySlotRefreshEnvelopeIncrement(ref slot, 0xF);
                return;

            case 0x12: // LFORE/LFOF/PLFOWS/PLFOS/ALFOWS/ALFOS
                if ((data & 0x8000) != 0)
                {
                slot.LfoIncrement = -1;
                return;
                }
                else if (slot.LfoIncrement == -1)
                {
                slot.LfoCounter = 0;
                }

                slot.LfoIncrement = _legacyLfoStep[(data >> 10) & 0x1F];
                if (((data >> 5) & 7) != 0)
                    slot.LfoFrequencySensitivity = (byte)(((data >> 5) & 7) + 7);
                else
                    slot.LfoFrequencySensitivity = 31;

                if ((data & 7) != 0)
                    slot.LfoEnvelopeSensitivity = (byte)(((data & 7) ^ 7) + 4);
                else
                    slot.LfoEnvelopeSensitivity = 31;

                switch ((data >> 8) & 3)
                {
                case 0:
                    slot.LfoFrequencyWave = _legacyLfoSawFrequency;
                    break;

                case 1:
                    slot.LfoFrequencyWave = _legacyLfoSquareFrequency;
                    break;

                case 2:
                    slot.LfoFrequencyWave = _legacyLfoTriangleFrequency;
                    break;

                case 3:
                    slot.LfoFrequencyWave = _legacyLfoNoiseFrequency;
                    break;
                }

                switch ((data >> 3) & 3)
                {
                case 0:
                    slot.LfoEnvelopeWave = _legacyLfoSawEnvelope;
                    return;

                case 1:
                    slot.LfoEnvelopeWave = _legacyLfoSquareEnvelope;
                    return;

                case 2:
                    slot.LfoEnvelopeWave = _legacyLfoTriangleEnvelope;
                    return;

                case 3:
                    slot.LfoEnvelopeWave = _legacyLfoNoiseEnvelope;
                    break;
                }
                return;

            case 0x14: // ISEL/OMXL
                if ((data & 7) != 0)
                    slot.InputMixLevel = (byte)(((data & 7) ^ 7) + 10);
                else
                    slot.InputMixLevel = 31;
                return;

            case 0x16: // DISDL/DIPAN/EFSDL/EFPAN
                if ((data & 0xE000) != 0)
                {
                // adjusted fr enveloppe calculation
                // some accuracy lose for panning here...
                slot.DirectLevelRight = slot.DirectLevelLeft = (byte)((((data >> 13) & 7) ^ 7) + 10);
                if ((data & 0x1000) != 0)
                {
                    // Panning Left
                    if ((data & 0xF00) == 0xF00)
                        slot.DirectLevelRight = 31;
                    else
                        slot.DirectLevelRight = (byte)(slot.DirectLevelRight + ((data >> 9) & 7));
                }
                else
                {
                    // Panning Right
                    if ((data & 0xF00) == 0xF00)
                        slot.DirectLevelLeft = 31;
                    else
                        slot.DirectLevelLeft = (byte)(slot.DirectLevelLeft + ((data >> 9) & 7));
                }
                }
                else
                {
                slot.DirectLevelRight = slot.DirectLevelLeft = (byte)(31); // muted
                }

                if ((data & 0xE0) != 0)
                {
                slot.EffectLevelRight = slot.EffectLevelLeft = (byte)((((data >> 5) & 7) ^ 7) + 10);
                if ((data & 0x10) != 0)
                {
                    // Panning Left
                    if ((data & 0xF) == 0xF)
                        slot.EffectLevelRight = 31;
                    else
                        slot.EffectLevelRight = (byte)(slot.EffectLevelRight + ((data >> 1) & 7));
                }
                else
                {
                    // Panning Right
                    if ((data & 0xF) == 0xF)
                        slot.EffectLevelLeft = 31;
                    else
                        slot.EffectLevelLeft = (byte)(slot.EffectLevelLeft + ((data >> 1) & 7));
                }
                }
                else
                {
                slot.EffectLevelRight = slot.EffectLevelLeft = (byte)(31); // muted
                }
                return;
        }
    }

    private byte ReadLegacySlotByte(uint address)
    {
        byte value = _registerRam[address ^ 3];
        if ((address & 0x1F) == 0)
            value &= 0xEF;
        return value;
    }

    private ushort ReadLegacySlotWord(uint address)
    {
        ushort value = BitConverter.ToUInt16(_registerRam.AsSpan((int)(address ^ 2)));
        if ((address & 0x1E) == 0)
            return value &= 0xEFFF;
        return value;
    }

}
