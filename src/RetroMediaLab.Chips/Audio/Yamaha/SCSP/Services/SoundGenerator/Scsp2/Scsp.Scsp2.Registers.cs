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
        ref Scsp2Slot slot = ref _scsp2Slots[(address & 0x3E0) >> 5];
        switch (address & 0x1F)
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
                slot.KeyRateShift = rateScaling == 0xF ? 4 : rateScaling >> 2;
                slot.Release = data & 0x1F;
                UpdateScsp2SlotEnvelope(ref slot);
                slot.SustainTarget = (((data >> 5) & 0x1F) << (5 + Scsp2FractionBits)) + Scsp2DecayStart;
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
                    slot.LfoStep = -1;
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

    // scsp2.c, ScspReadWordDirect, for the common register page.
    private ushort ReadScsp2CommonWord(uint address)
    {
        switch (address)
        {
            case 0x04:
                return ReadScsp2MidiInput();
            case 0x08:
                ref Scsp2Slot slot = ref _scsp2Slots[_monitorSlot];
                uint addressCounter = (slot.Address >> (Scsp2FractionBits + 12)) & 0xF;
                int phase = 3 - (int)slot.Phase;
                int envelope = 31 - (slot.LastEnvelope >> 27);
                return unchecked((ushort)((addressCounter << 7) | (uint)(phase << 5) | (uint)envelope));
            case 0x20:
                return unchecked((ushort)_soundInterruptPending);
            case 0x2C:
                return unchecked((ushort)_mainInterruptPending);
            default:
                return BitConverter.ToUInt16(_registerRam.AsSpan(0x400 + (int)(address ^ 2)));
        }
    }

    // scsp2.c, ScspWriteByteDirect, for the common register page.
    private void WriteScsp2CommonByte(uint address, byte data)
    {
        switch (address)
        {
            case 0x1E:
                data &= 7;
                _soundInterruptEnable = (_soundInterruptEnable & 0xFF) | (data << 8);
                RecalculateSoundInterrupt();
                break;
            case 0x1F:
                _soundInterruptEnable = (_soundInterruptEnable & 0xFF00) | data;
                RecalculateSoundInterrupt();
                break;
            case 0x20:
            case 0x2C:
                return;
            case 0x21:
                if ((data & 0x20) != 0)
                    SoundInterrupt(0x20);
                return;
            case 0x2A:
                data &= 7;
                _mainInterruptEnable = (_mainInterruptEnable & 0xFF) | (data << 8);
                CheckMainInterrupts(0x700);
                break;
            case 0x2B:
                _mainInterruptEnable = (_mainInterruptEnable & 0xFF00) | data;
                CheckMainInterrupts(0x700);
                break;
            case 0x2D:
                if ((data & 0x20) != 0)
                    MainInterrupt(0x20);
                return;
            case 0x18:
            case 0x1A:
            case 0x1C:
                data &= 7;
                _timers[(address - 0x18) >> 1].Control = data;
                break;
            case 0x19:
            case 0x1B:
            case 0x1D:
                _timers[(address - 0x18) >> 1].Reload = data;
                break;
            case <= 0x09:
            case >= 0x12 and <= 0x1D:
            case >= 0x22 and <= 0x29:
            case 0x2E:
            case 0x2F:
            {
                uint aligned = address & ~1u;
                ushort cached = BitConverter.ToUInt16(_registerRam.AsSpan(0x400 + (int)(aligned ^ 2)));
                ushort word = (address & 1) != 0
                    ? (ushort)((cached & 0xFF00) | data)
                    : (ushort)((cached & 0x00FF) | (data << 8));
                WriteScsp2CommonWord(aligned, word);
                return;
            }
        }

        _registerRam[0x400 + (address ^ 3)] = data;
    }

    // scsp2.c, ScspWriteWordDirect, for the common register page.
    private void WriteScsp2CommonWord(uint address, ushort data)
    {
        switch (address)
        {
            case 0x00:
                data &= 0x030F;
                _mem4b = (uint)((data >> 9) & 1);
                _masterVolume = data & 0xF;
                NotifySoundMemoryMappingChanged();
                break;
            case 0x02:
                data &= 0x01FF;
                _ringLength = (data >> 7) & 3;
                _ringBase = (data & 0x7F) << 13;
                break;
            case 0x04:
                return;
            case 0x06:
                data &= 0x00FF;
                SendMidiOutput((byte)data);
                break;
            case 0x08:
                data &= 0x7800;
                _monitorSlot = (data >> 11) & 0x1F;
                break;
            case 0x12:
                data &= 0xFFFE;
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xF0000) | data;
                break;
            case 0x14:
                data &= 0xFFFE;
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xFFFF) | ((data & 0xF000) << 4);
                _dmaRegisterAddress = data & 0xFFF;
                break;
            case 0x16:
                data &= 0x7FFE;
                _dmaFlags = ((data >> 8) & 0x70) | (_dmaFlags & 0x10);
                _dmaLength = data & 0xFFF;
                BitConverter.TryWriteBytes(_registerRam.AsSpan(0x400 + (int)(address ^ 2)), data);
                if ((data & 0x1000) != 0)
                    ExecuteScsp2Dma();
                return;
            case 0x18:
            case 0x1A:
            case 0x1C:
                data &= 0x07FF;
                ref Timer timer = ref _timers[(address - 0x18) >> 1];
                timer.Control = (data >> 8) & 7;
                timer.Reload = data & 0xFF;
                break;
            case 0x1E:
                data &= 0x07FF;
                _soundInterruptEnable = data;
                RecalculateSoundInterrupt();
                break;
            case 0x20:
                if ((data & 0x20) != 0)
                    SoundInterrupt(0x20);
                return;
            case 0x22:
                _soundInterruptPending &= ~data;
                RecalculateSoundInterrupt();
                return;
            case 0x24:
                data &= 0x00FF;
                _soundInterruptLevel0 = data;
                RecalculateSoundInterrupt();
                break;
            case 0x26:
                data &= 0x00FF;
                _soundInterruptLevel1 = data;
                RecalculateSoundInterrupt();
                break;
            case 0x28:
                data &= 0x00FF;
                _soundInterruptLevel2 = data;
                RecalculateSoundInterrupt();
                break;
            case 0x2A:
                data &= 0x07FF;
                _mainInterruptEnable = data;
                CheckMainInterrupts(0x7FF);
                break;
            case 0x2C:
                if ((data & 0x20) != 0)
                    MainInterrupt(0x20);
                return;
            case 0x2E:
                _mainInterruptPending &= ~data;
                return;
        }

        BitConverter.TryWriteBytes(_registerRam.AsSpan(0x400 + (int)(address ^ 2)), data);
    }

}
