namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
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
                int envelope = MonitorEnvelopeMask -
                    (Math.Clamp(slot.LastEnvelope, 0, Scsp2TableMask) >> (Scsp2VolumeBits - MonitorEnvelopeBits));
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
            case 0x06:
                return;
            case 0x07:
                WriteScsp2CommonWord(0x06, data);
                return;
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
                CheckMainInterrupts(MainInterruptHighMask);
                break;
            case 0x2B:
                _mainInterruptEnable = (_mainInterruptEnable & 0xFF00) | data;
                CheckMainInterrupts(MainInterruptLowMask);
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
                uint memoryMode = (uint)((data >> 9) & 1);
                _masterVolume = data & SoundMasterVolumeMask;
                if (_mem4b != memoryMode)
                {
                    _mem4b = memoryMode;
                    for (int i = 0; i < _scsp2Slots.Length; i++)
                        if (_scsp2Slots[i].Envelope < Scsp2DecayEnd)
                            UpdateScsp2SlotAddress(ref _scsp2Slots[i]);
                    NotifySoundMemoryMappingChanged();
                }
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
                CheckMainInterrupts(InterruptSourceMask);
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
