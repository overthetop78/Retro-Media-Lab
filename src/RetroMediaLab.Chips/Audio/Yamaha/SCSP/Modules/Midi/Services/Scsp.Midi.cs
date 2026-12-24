namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void SendMidiInput(byte data)
    {
        bool wasEmpty = (_midiFlags & MidiInputEmpty) != 0;
        _midiFlags &= ~MidiInputEmpty;
        if (_midiInputCount >= MidiFifoCapacity)
        {
            _midiFlags |= MidiInputOverflow;
            return;
        }

        _midiInput[_midiInputCount++] = data;
        if (_midiInputCount >= MidiFifoCapacity)
            _midiFlags |= MidiInputFull;

        if (wasEmpty)
        {
            SoundInterrupt(MidiInputInterrupt);
            MainInterrupt(MidiInputInterrupt);
        }
    }

    private void SendMidiOutput(byte data)
    {
        _midiFlags &= ~MidiOutputEmpty;
        if (_midiOutputCount >= MidiFifoCapacity)
            return;
        _midiOutput[_midiOutputCount++] = data;
        if (_midiOutputCount >= MidiFifoCapacity)
            _midiFlags |= MidiOutputFull;
        ClearMidiInterrupt(MidiOutputInterrupt);
    }

    private byte ReadMidiInput()
    {
        _midiFlags &= ~(MidiInputOverflow | MidiInputFull);
        if (_midiInputCount == 0)
            return MidiEmptyData;

        if (_midiInputCount > 1)
        {
            SoundInterrupt(MidiInputInterrupt);
            MainInterrupt(MidiInputInterrupt);
        }
        else
            _midiFlags |= MidiInputEmpty;

        byte data = _midiInput[0];
        switch ((--_midiInputCount) & (MidiFifoCapacity - 1))
        {
            case 1:
                _midiInput[0] = _midiInput[1];
                break;
            case 2:
                _midiInput[0] = _midiInput[1];
                _midiInput[1] = _midiInput[2];
                break;
            case 3:
                _midiInput[0] = _midiInput[1];
                _midiInput[1] = _midiInput[2];
                _midiInput[2] = _midiInput[3];
                break;
        }
        if (_midiInputCount == 0)
            ClearMidiInterrupt(MidiInputInterrupt);
        return data;
    }

    public byte ReadMidiOutput()
    {
        _midiFlags &= ~MidiOutputFull;
        if (_midiOutputCount == 0)
            return MidiEmptyData;

        if (_midiOutputCount == 1)
        {
            _midiFlags |= MidiOutputEmpty;
            SoundInterrupt(MidiOutputInterrupt);
            MainInterrupt(MidiOutputInterrupt);
        }

        byte data = _midiOutput[0];
        switch ((--_midiOutputCount) & (MidiFifoCapacity - 1))
        {
            case 1:
                _midiOutput[0] = _midiOutput[1];
                break;
            case 2:
                _midiOutput[0] = _midiOutput[1];
                _midiOutput[1] = _midiOutput[2];
                break;
            case 3:
                _midiOutput[0] = _midiOutput[1];
                _midiOutput[1] = _midiOutput[2];
                _midiOutput[2] = _midiOutput[3];
                break;
        }
        return data;
    }

    private ushort ReadScsp2MidiInput()
    {
        _midiFlags &= ~(MidiInputOverflow | MidiInputFull);
        byte data = MidiEmptyData;
        if (_midiInputCount > 0)
        {
            data = _midiInput[0];
            _midiInput[0] = _midiInput[1];
            _midiInput[1] = _midiInput[2];
            _midiInput[2] = _midiInput[3];
            _midiInputCount--;
            if (_midiInputCount == 0)
            {
                _midiFlags |= MidiInputEmpty;
                ClearMidiInterrupt(MidiInputInterrupt);
            }
            else
            {
                _midiFlags &= ~MidiInputEmpty;
                MainInterrupt(MidiInputInterrupt);
                SoundInterrupt(MidiInputInterrupt);
            }
        }

        return (ushort)((_midiFlags << MidiStatusShift) | data);
    }

    private void ClearMidiInterrupt(int mask)
    {
        _soundInterruptPending &= ~mask;
        _mainInterruptPending &= ~mask;
        RecalculateSoundInterrupt();
    }

}
