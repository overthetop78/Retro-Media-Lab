namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void WriteScsp2SlotByte(uint address, byte data)
    {
        uint aligned = address & ~1u;
        ushort cached = BitConverter.ToUInt16(_registerRam.AsSpan((int)(aligned ^ 2)));
        ushort word = (address & 1) != 0
            ? (ushort)((cached & 0xFF00) | data)
            : (ushort)((cached & 0x00FF) | (data << 8));
        WriteScsp2SlotWord(aligned, word);
    }

    private void WriteScsp2SlotWord(uint address, ushort data)
    {
        ref Scsp2Slot slot = ref _scsp2Slots[(address >> SoundSlotRegisterAddressBits) & SoundSlotMask];
        switch (address & (SoundSlotRegisterBytes - 1))
        {
            case 0x00:
                slot.Key = (data & 0x800) != 0;
                slot.Source = (uint)(data >> 7) & 3;
                slot.LoopControl = (uint)(data >> 5) & 3;
                slot.Pcm8 = (data & 0x10) != 0;
                slot.Start = ((uint)(data & 0xF) << 16) | (slot.Start & 0xFFFF);
                UpdateScsp2SlotFunction(ref slot);
                if (slot.Envelope < Scsp2DecayEnd)
                    UpdateScsp2SlotAddress(ref slot);
                if ((data & 0x1000) != 0)
                    ApplyScsp2Keys();
                data &= 0x0FFF;
                break;
            case 0x02:
                slot.Start = (slot.Start & 0xF0000) | data;
                if (slot.Envelope < Scsp2DecayEnd)
                    UpdateScsp2SlotAddress(ref slot);
                break;
            case 0x04:
                slot.LoopStart = data;
                if (slot.Envelope < Scsp2DecayEnd)
                    UpdateScsp2SlotAddress(ref slot);
                break;
            case 0x06:
                slot.LoopEnd = data;
                if (slot.Envelope < Scsp2DecayEnd)
                    UpdateScsp2SlotAddress(ref slot);
                break;
            case 0x08:
                slot.Sustain = (data >> 11) & 0x1F;
                slot.Decay = (data >> 6) & 0x1F;
                slot.Attack = data & 0x1F;
                UpdateScsp2SlotEnvelope(ref slot);
                break;
            case 0x0A:
                data &= 0x7FFF;
                int rateScaling = (data >> 10) & 0xF;
                slot.KeyRateShift = rateScaling == 0xF ? Scsp2KeyScaleDisabledShift : rateScaling >> 2;
                slot.Release = data & 0x1F;
                UpdateScsp2SlotEnvelope(ref slot);
                slot.SustainTarget = (((data >> 5) & 0x1F) << (5 + Scsp2FractionBits)) + Scsp2DecayStart;
                if (slot.Phase == Scsp2EnvelopePhase.Decay)
                    slot.EnvelopeTarget = slot.SustainTarget;
                break;
            case 0x0C:
                data &= 0x03FF;
                slot.Volume = _scsp2TotalLevel[data & 0xFF];
                break;
            case 0x10:
                data &= 0x7BFF;
                int octave = (data >> 11) & 0xF;
                slot.OctaveShift = (octave & 8) != 0 ? 23 - octave : 7 - octave;
                slot.Step = ((0x400u + (uint)(data & 0x3FF)) << 7) >> slot.OctaveShift;
                UpdateScsp2SlotEnvelope(ref slot);
                break;
            case 0x12:
                slot.FrequencyWave = (data >> 8) & 3;
                slot.AmplitudeWave = (data >> 3) & 3;
                if ((data & 0x8000) != 0)
                {
                    slot.LfoStep = 0;
                    slot.LfoCounter = 0;
                    slot.FrequencyShift = -1;
                    slot.AmplitudeShift = -1;
                }
                else
                {
                    slot.LfoStep = _scsp2LfoStep[(data >> 10) & 0x1F];
                    slot.FrequencyShift = ((data >> 5) & 7) - 1;
                    int strength = data & 7;
                    slot.AmplitudeShift = strength == 0 ? -1 : 11 - strength;
                }
                UpdateScsp2SlotFunction(ref slot);
                break;
            case 0x14:
                data &= 0x007F;
                break;
            case 0x16:
                int level = (data >> 13) & 7;
                int pan = (data >> 8) & 0x1F;
                if (level == 0)
                {
                    level = (data >> 5) & 7;
                    pan = data & 0x1F;
                }
                slot.LeftShift = slot.RightShift = level == 0 ? 31 : 7 - level + 10;
                if (level != 0)
                {
                    if ((pan & 0x10) != 0)
                        slot.RightShift = pan == 0x1F ? 31 : slot.RightShift + ((pan >> 1) & 7);
                    else
                        slot.LeftShift = pan == 0xF ? 31 : slot.LeftShift + ((pan >> 1) & 7);
                }
                UpdateScsp2SlotFunction(ref slot);
                break;
        }
        BitConverter.TryWriteBytes(_registerRam.AsSpan((int)(address ^ 2)), data);
    }
}
