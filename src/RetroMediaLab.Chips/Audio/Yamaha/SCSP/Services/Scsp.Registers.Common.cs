namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void WriteCommonByte(uint address, byte data)
    {
        address &= 0x3F;
        if (_useScsp2)
        {
            WriteScsp2CommonByte(address, data);
            return;
        }

        _registerRam[0x400 + (address ^ 3)] = data;
        switch (address)
        {
            case 0x00:
                _mem4b = (uint)((data >> 1) & 1);
                if (_accurate is not null) _accurate.Dac18Bit = (data & 1) != 0;
                NotifySoundMemoryMappingChanged();
                return;

            case 0x01:
                _masterVolume = data & 0xF;
                return;

            case 0x02:
                _ringLength = (_ringLength & 1) + ((data & 1) << 1);
                return;

            case 0x03:
                _ringLength = (_ringLength & 2) + ((data >> 7) & 1);
                _ringBase = _useNewScsp ? data & 0x7F : (data & 0x7F) * (4 * 1024 * 2);
                return;

            case 0x07:
                SendMidiOutput(data);
                return;

            case 0x08:
                _monitorSlot = (data >> 3) & 0x1F;
                UpdateMonitor();
                return;

            case 0x12:
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xF00FE) + (data << 8);
                return;

            case 0x13:
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xFFF00) + (data & 0xFE);
                return;

            case 0x14:
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xFFFE) + ((data & 0xF0) << 12);
                _dmaRegisterAddress = (_dmaRegisterAddress & 0xFE) + ((data & 0xF) << 8);
                return;

            case 0x15:
                _dmaRegisterAddress = (_dmaRegisterAddress & 0xF00) + (data & 0xFE);
                return;

            case 0x16:
                _dmaLength = (_dmaLength & 0xFE) + ((data & 0xF) << 8);
                _dmaFlags = data & 0xF0;
                if ((_dmaFlags & 0x10) != 0) CompleteLegacyDma();
                return;

            case 0x17:
                _dmaLength = (_dmaLength & 0xF00) + (data & 0xFE);
                return;

            case 0x18:
            case 0x1A:
            case 0x1C:
                _timers[(address - 0x18) >> 1].Control = data & 7;
                return;

            case 0x19:
            case 0x1B:
            case 0x1D:
                _timers[(address - 0x18) >> 1].Reload = data;
                return;

            case 0x1E:
                _soundInterruptEnable = (_soundInterruptEnable & 0xFF) | (data << 8);
                RecalculateSoundInterrupt();
                return;

            case 0x1F:
                _soundInterruptEnable = (_soundInterruptEnable & 0x700) | data;
                RecalculateSoundInterrupt();
                return;

            case 0x21:
                if ((data & 0x20) != 0) SoundInterrupt(0x20);
                return;

            case 0x22:
                _soundInterruptPending &= ~(data << 8);
                RecalculateSoundInterrupt();
                return;

            case 0x23:
                _soundInterruptPending &= ~data;
                RecalculateSoundInterrupt();
                return;

            case 0x25:
                _soundInterruptLevel0 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x27:
                _soundInterruptLevel1 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x29:
                _soundInterruptLevel2 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x2A:
                _mainInterruptEnable = (_mainInterruptEnable & MainInterruptLowMask) | (data << 8);
                CheckMainInterrupts(MainInterruptHighMask);
                return;

            case 0x2B:
                _mainInterruptEnable = (_mainInterruptEnable & MainInterruptHighMask) | data;
                CheckMainInterrupts(MainInterruptLowMask);
                return;

            case 0x2D:
                if ((data & 0x20) != 0) MainInterrupt(0x20);
                return;

            case 0x2E:
                _mainInterruptPending &= ~(data << 8);
                return;

            case 0x2F:
                _mainInterruptPending &= ~data;
                return;
        }
    }

    private void WriteCommonWord(uint address, ushort data)
    {
        address &= 0x3E;
        if (_useScsp2)
        {
            WriteScsp2CommonWord(address, data);
            return;
        }

        BitConverter.TryWriteBytes(_registerRam.AsSpan(0x400 + (int)(address ^ 2)), data);

        switch (address)
        {
            case 0x00:
                _mem4b = (uint)((data >> 9) & 1);
                if (_accurate is not null) _accurate.Dac18Bit = (data & 0x100) != 0;
                _masterVolume = data & 0xF;
                NotifySoundMemoryMappingChanged();
                return;

            case 0x02:
                _ringLength = (data >> 7) & 3;
                _ringBase = _useNewScsp ? data & 0x7F : (data & 0x7F) * (4 * 1024 * 2);
                return;

            case 0x06:
                SendMidiOutput((byte)(data & 0xFF));
                return;

            case 0x08:
                _monitorSlot = (data >> 11) & 0x1F;
                UpdateMonitor();
                return;

            case 0x12:
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xF0000) + (data & 0xFFFE);
                return;

            case 0x14:
                _dmaMemoryAddress = (_dmaMemoryAddress & 0xFFFE) + ((data & 0xF000) << 4);
                _dmaRegisterAddress = data & 0xFFE;
                return;

            case 0x16:
                _dmaLength = data & 0xFFE;
                _dmaFlags = (data >> 8) & 0xF0;
                if ((_dmaFlags & 0x10) != 0)
                    CompleteLegacyDma();
                return;

            case 0x18:
            case 0x1A:
            case 0x1C:
                ref Timer timer = ref _timers[(address - 0x18) >> 1];
                timer.Control = (data >> 8) & 7;
                timer.Reload = data & 0xFF;
                return;

            case 0x1E:
                _soundInterruptEnable = data;
                RecalculateSoundInterrupt();
                return;

            case 0x20:
                if ((data & 0x20) != 0) SoundInterrupt(0x20);
                return;

            case 0x22:
                _soundInterruptPending &= ~data;
                RecalculateSoundInterrupt();
                return;

            case 0x24:
                _soundInterruptLevel0 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x26:
                _soundInterruptLevel1 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x28:
                _soundInterruptLevel2 = data;
                RecalculateSoundInterrupt();
                return;

            case 0x2A:
                _mainInterruptEnable = data;
                CheckMainInterrupts(0x7FF);
                return;

            case 0x2C:
                if ((data & 0x20) != 0) MainInterrupt(0x20);
                return;

            case 0x2E:
                _mainInterruptPending &= ~data;
                return;
        }
    }

    private byte ReadCommonByte(uint address)
    {
        address &= 0x3F;
        if (_useScsp2)
        {
            if (address == 0x04)
                return (byte)_midiFlags;
            ushort data = ReadScsp2CommonWord(address & ~1u);
            return (address & 1) != 0 ? unchecked((byte)data) : (byte)(data >> 8);
        }

        switch (address)
        {
            case 0x01:
                _registerRam[0x400 + (address ^ 3)] &= 0x0F;
                break;
            case 0x04: return (byte)_midiFlags;
            case 0x05: return ReadMidiInput();
            case 0x07: return ReadMidiOutput();
            case 0x08: return unchecked((byte)(_callAddress >> 8));
            case 0x09: return unchecked((byte)((_callAddress & 0xE0) | (_envelopePhase << 5) | _envelopeLevel));
            case 0x12:
            case 0x13:
            case 0x14:
            case 0x15:
            case 0x17: return 0;
            case 0x16: return (byte)(_dmaFlags & 0x70);
            case 0x1E: return unchecked((byte)(_soundInterruptEnable >> 8));
            case 0x1F: return unchecked((byte)_soundInterruptEnable);
            case 0x20: return unchecked((byte)(_soundInterruptPending >> 8));
            case 0x21: return unchecked((byte)_soundInterruptPending);
            case 0x2C: return unchecked((byte)(_mainInterruptPending >> 8));
            case 0x2D: return unchecked((byte)_mainInterruptPending);
        }

        return _registerRam[0x400 + (address ^ 3)];
    }

    private ushort ReadCommonWord(uint address)
    {
        address &= 0x3E;
        if (_useScsp2)
            return ReadScsp2CommonWord(address);

        int offset = 0x400 + (int)(address ^ 2);
        switch (address)
        {
            case 0x00:
                BitConverter.TryWriteBytes(_registerRam.AsSpan(offset), (ushort)(BitConverter.ToUInt16(_registerRam.AsSpan(offset)) & 0xFF0F));
                break;
            case 0x04:
            {
                int data = _midiFlags << 8;
                data |= ReadMidiInput();
                return (ushort)data;
            }
            case 0x06: return ReadMidiOutput();
            case 0x08: return unchecked((ushort)((_callAddress & 0x780) | (_envelopePhase << 5) | _envelopeLevel));
            case 0x12:
            case 0x14: return 0;
            case 0x16: return (ushort)((_dmaFlags & 0x70) << 8);
            case 0x18:
            case 0x1A:
            case 0x1C:
                return (ushort)(_timers[(address - 0x18) >> 1].Control << 8);
            case 0x1E: return unchecked((ushort)_soundInterruptEnable);
            case 0x20: return unchecked((ushort)_soundInterruptPending);
            case 0x2C: return unchecked((ushort)_mainInterruptPending);
        }

        return BitConverter.ToUInt16(_registerRam.AsSpan(offset));
    }
}
