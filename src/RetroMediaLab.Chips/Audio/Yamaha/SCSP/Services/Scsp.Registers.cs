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
                _mainInterruptEnable = (_mainInterruptEnable & 0xFF) | (data << 8);
                return;

            case 0x2B:
                _mainInterruptEnable = (_mainInterruptEnable & 0x700) | data;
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

    public void WriteByte(uint address, byte data)
    {
        WriteByteDirect(address, data);
    }

    private void WriteByteDirect(uint address, byte data)
    {
        address &= 0xFFF;

        if (address < 0x400)
            {
                if (_accurate is not null)
                    _accurate.WriteSlotByte(address, data);
                else if (_useScsp2)
                    WriteScsp2SlotByte(address, data);
                else if (_useNewScsp)
                    WriteNewSlotByte(address, data);
                else
                    WriteLegacySlotByte(address >> 5, address, data);

                return;
            }
        else if (address < 0x600)
            {
                if (address < 0x440)
                    {
                    WriteCommonByte(address, data);

                    return;
                    }
            }
        else if (_accurate is not null && address < 0x700)
            {
                if (address < 0x680) _accurate.WriteStackByte(address, data);
            }
        else if (_useScsp2 && address < 0x680)
            {
                int shift = (int)((address & 1) ^ 1) << 3;
                uint index = (address & 0x7F) >> 1;
                _soundStack[index] = (ushort)((_soundStack[index] & ~(0xFF << shift)) | (data << shift));
            }
        else if (address is >= 0x700 and < 0xee4)
            {
                int shift = (int)((address & 1) ^ 1) << 3;
                ushort word = ReadWord(address);
                word = (ushort)((word & ~(0xFF << shift)) | (data << shift));
                WriteWordDirect(address & ~1u, word);
                return;
            }

    }

    public void WriteWord(uint address, ushort data)
    {
        WriteWordDirect(address, data);
    }

    private void WriteWordDirect(uint address, ushort data)
    {

        address &= 0xFFE;

        if (address < 0x400)
            {
                if (_accurate is not null)
                    _accurate.WriteSlotWord(address, data);
                else if (_useScsp2)
                    WriteScsp2SlotWord(address & ~1u, data);
                else if (_useNewScsp)
                    WriteNewSlotWord(address, data);
                else
                    WriteLegacySlotWord(address >> 5, address, data);

                return;
            }
        else if (address < 0x600)
            {
                if (address < 0x440)
                    {
                    WriteCommonWord(address, data);

                    return;
                    }
            }
        else if (_accurate is not null && address < 0x700)
            {
                if (address < 0x680) _accurate.WriteStackWord(address, data);
            }
        else if (_useScsp2 && address < 0x680)
            {
                _soundStack[(address & 0x7F) >> 1] = data;
            }
        else if (address >= 0x700 && address < 0x780)
        {
            uint index = (address - 0x700) / 2;
            _dsp.SetCoefficient((uint)data >> 3, index);
        }
        else if (address >= 0x780 && address < 0x7C0)
        {
            _dsp.SetMemoryAddress(data, (address - 0x780) / 2);
        }
        else if (address >= 0x800 && address < 0xC00)
        {
            uint index = (address - 0x800) / 8;
            ulong currentValue = _dsp.GetMpro(index);

            switch (address & 0xf)
            {
            case 0:
            case 8:
                    currentValue = (currentValue & 0x0000ffffffffffff) | (ulong)data << 48;
                    break;
            case 2:
            case 0xa:
                    currentValue = (currentValue & 0xffff0000ffffffff) | (ulong)data << 32;
                    break;
            case 4:
            case 0xc:
                    currentValue = (currentValue  & 0xffffffff0000ffff) | (ulong)data << 16;
                    break;
            case 6:
            case 0xe:
                    currentValue = (currentValue & 0xffffffffffff0000) | data;
                    break;
            default:
                    break;
            }

            _dsp.SetMpro(currentValue, index);
        }
        else if (address is >= 0xC00 and < 0xEE4)
        {
            _dsp.AccessDataRegister(address, data);
        }
        else if (!_useScsp2 && address is >= 0x7C0 and < 0x800)
            BitConverter.TryWriteBytes(_registerRam.AsSpan(0x700 + (int)((address & 0x3FF) ^ 2)), data);

    }

    public void WriteLong(uint address, uint data)
    {
        address &= _useScsp2 ? 0xFFFu : 0xFFCu;
        if (!_useScsp2 && _accurate is null && address >= 0x440)
        {
            if (address is < 0x700 or >= 0xEE4)
                return;
        }

        WriteWordDirect(address, (ushort)(data >> 16));
        WriteWordDirect(address + 2, unchecked((ushort)data));
    }

    public byte ReadByte(uint address)
    {
        address &= 0xFFF;

        if (address < 0x400)
            {
                if (_accurate is not null) return _accurate.ReadSlotByte(address);
                if (_useScsp2)
                    return _registerRam[address ^ 3];
                if (_useNewScsp)
                    return ReadNewSlotByte(address);
                else
                    return ReadLegacySlotByte(address);
            }
        else if (address < 0x600)
            {
                if (address < 0x440) return ReadCommonByte(address);
            }
        else if (_accurate is not null && address < 0x700)
            {
                return address < 0x680 ? _accurate.ReadStackByte(address) : (byte)0;
            }
        else if (_useScsp2 && address < 0x680)
            {
                int shift = (int)((address & 1) ^ 1) << 3;
                return unchecked((byte)(_soundStack[(address & 0x7F) >> 1] >> shift));
            }
        else if (address is >= 0x700 and < 0xee4)
            {
                int shift = (int)((address & 1) ^ 1) << 3;
                return unchecked((byte)(ReadWord(address) >> shift));
            }

        return 0;
    }

    public ushort ReadWord(uint address)
    {

        address &= 0xFFE;

        if (address < 0x400)
            {
                if (_accurate is not null) return _accurate.ReadSlotWord(address);
                if (_useScsp2)
                    return BitConverter.ToUInt16(_registerRam.AsSpan((int)((address & ~1u) ^ 2)));
                if (_useNewScsp)
                    return ReadNewSlotWord(address);
                else
                    return ReadLegacySlotWord(address);
            }
        else if (address < 0x600)
            {
                if (address < 0x440) return ReadCommonWord(address);
            }
        else if (_accurate is not null && address < 0x700)
            {
                return address < 0x680 ? _accurate.ReadStackWord(address) : (ushort)0;
            }
        else if ((_useScsp2 && address < 0x680) || (!_useScsp2 && _useNewScsp && address < 0x700))
            {
                return _soundStack[(address & 0x7F) >> 1];
            }
        else if (address >= 0x700 && address < 0x780)
        {
            uint index = (address - 0x700) / 2;
            return unchecked((ushort)(_dsp.GetCoefficient(index) << 3));
        }
        else if (address >= 0x780 && address < 0x7C0)
        {
            uint index = (address - 0x780) / 2;
            return unchecked((ushort)(_dsp.GetMemoryAddress(index)));
        }
        else if (address >= 0x800 && address < 0xC00)
        {
            uint index = (address - 0x800) / 8;
            ulong value = _dsp.GetMpro(index);
            switch (address & 0xf)
            {
            case 0:
            case 8:
                    return (ushort)((value >> 48) & 0xffff);
            case 2:
            case 0xa:
                    return (ushort)((value >> 32) & 0xffff);
            case 4:
            case 0xc:
                    return (ushort)((value >> 16) & 0xffff);
            case 6:
            case 0xe:
                    return (ushort)(value & 0xFFFF);
            default:
                    break;
            }
        }
        else if (address is >= 0xC00 and < 0xEE4)
        {
            return _dsp.AccessDataRegister(address);
        }

        return 0;
    }

    public uint ReadLong(uint address)
    {
        address &= 0xFFC;
        if (!_useScsp2 && _accurate is null && address >= 0x440 && (address < 0x700 || address >= 0xEE4))
            return 0;
        return ((uint)ReadWord(address) << 16) | ReadWord(address + 2);
    }

}
