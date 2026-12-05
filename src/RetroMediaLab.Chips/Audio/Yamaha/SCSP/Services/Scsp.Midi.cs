using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void SendMidiInput(byte data)
    {
        if ((_midiFlags & MidiInputEmpty) != 0)
        {
            SoundInterrupt(0x8);
            MainInterrupt(0x8);
        }

        _midiFlags &= ~MidiInputEmpty;
        if (_midiInputCount > 3)
        {
            _midiFlags |= MidiInputOverflow;
            return;
        }

        _midiInput[_midiInputCount++] = data;
        if (_midiInputCount > 3)
            _midiFlags |= MidiInputFull;
    }

    private void SendMidiOutput(byte data)
    {
        _midiFlags &= ~MidiOutputEmpty;
        if (_midiOutputCount > 3)
            return;
        _midiOutput[_midiOutputCount++] = data;
        if (_midiOutputCount > 3)
            _midiFlags |= MidiOutputFull;
        ClearMidiInterrupt(0x200);
    }

    private byte ReadMidiInput()
    {
        _midiFlags &= ~(MidiInputOverflow | MidiInputFull);
        if (_midiInputCount == 0)
            return 0xFF;

        if (_midiInputCount > 1)
        {
            SoundInterrupt(0x8);
            MainInterrupt(0x8);
        }
        else
            _midiFlags |= MidiInputEmpty;

        byte data = _midiInput[0];
        switch ((--_midiInputCount) & 3)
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
            ClearMidiInterrupt(0x008);
        return data;
    }

    public byte ReadMidiOutput()
    {
        _midiFlags &= ~MidiOutputFull;
        if (_midiOutputCount == 0)
            return 0xFF;

        if (_midiOutputCount == 1)
        {
            _midiFlags |= MidiOutputEmpty;
            SoundInterrupt(0x200);
            MainInterrupt(0x200);
        }

        byte data = _midiOutput[0];
        switch ((--_midiOutputCount) & 3)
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
        byte data = 0xFF;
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
                ClearMidiInterrupt(0x008);
            }
            else
            {
                _midiFlags &= ~MidiInputEmpty;
                MainInterrupt(0x8);
                SoundInterrupt(0x8);
            }
        }

        return (ushort)((_midiFlags << 8) | data);
    }

    private void ClearMidiInterrupt(int mask)
    {
        _soundInterruptPending &= ~mask;
        _mainInterruptPending &= ~mask;
        if ((_soundInterruptEnable & _soundInterruptPending & 0x7FF) == 0)
            _soundCpu.SetInterruptLevel(0);
        else
            CheckSoundInterrupts(0x7FF);
    }

}
