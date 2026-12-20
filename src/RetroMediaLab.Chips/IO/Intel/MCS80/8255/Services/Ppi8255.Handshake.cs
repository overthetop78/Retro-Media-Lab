using RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Enums;
using Ppi8255Constants = RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Constants.Ppi8255Constants;

namespace RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services;

public sealed partial class Ppi8255
{
    private bool _ibfA;
    private bool _ibfB;
    private bool _obfA = true;
    private bool _obfB = true;
    private bool _inteInputA;
    private bool _inteOutputA;
    private bool _inteB;
    private bool _intrA;
    private bool _intrB;
    private bool _readingA;
    private bool _readingB;
    private bool _writingA;
    private bool _writingB;

    public void SetPortCInput(byte levels)
    {
        var changed = (byte)(_inputC ^ levels);
        _inputC = levels;
        if (_resetHigh || changed == 0) return;
        byte groups = 0;
        if (IsInputHandshake(Ppi8255Constants.PortA) && (changed & Ppi8255Constants.InputStrobeA) != 0)
        {
            groups |= Ppi8255Constants.ObserveA;
            if ((levels & Ppi8255Constants.InputStrobeA) == 0) _ibfA = true;
            else _inputA = ReadPortA?.Invoke() ?? byte.MaxValue;
        }
        if (IsInputHandshake(Ppi8255Constants.PortB) && (changed & Ppi8255Constants.HandshakeB) != 0)
        {
            groups |= Ppi8255Constants.ObserveB;
            if ((levels & Ppi8255Constants.HandshakeB) == 0) _ibfB = true;
            else _inputB = ReadPortB?.Invoke() ?? byte.MaxValue;
        }
        if (IsOutputHandshake(Ppi8255Constants.PortA) && (changed & Ppi8255Constants.OutputAcknowledgeA) != 0)
        {
            groups |= Ppi8255Constants.ObserveA;
            if ((levels & Ppi8255Constants.OutputAcknowledgeA) == 0) _obfA = true;
        }
        if (IsOutputHandshake(Ppi8255Constants.PortB) && (changed & Ppi8255Constants.HandshakeB) != 0)
        {
            groups |= Ppi8255Constants.ObserveB;
            if ((levels & Ppi8255Constants.HandshakeB) == 0) _obfB = true;
        }
        if (groups == 0) return;
        UpdateInterrupts(groups);
        Publish();
    }

    private void UpdateInterrupts(byte groups = Ppi8255Constants.ObserveA | Ppi8255Constants.ObserveB)
    {
        if ((groups & Ppi8255Constants.ObserveA) != 0)
        {
            var input = _ibfA && _inteInputA && (_inputC & Ppi8255Constants.InputStrobeA) != 0 && !_readingA;
            var output = _obfA && _inteOutputA && (_inputC & Ppi8255Constants.OutputAcknowledgeA) != 0 && !_writingA;
            _intrA = !_resetHigh && (_modeA == PpiMode.Bidirectional ? input || output
                : _modeA == PpiMode.Strobed && (_aInput ? input : output));
        }
        if ((groups & Ppi8255Constants.ObserveB) != 0)
            _intrB = !_resetHigh && _modeB == PpiMode.Strobed && _inteB
                && (_inputC & Ppi8255Constants.HandshakeB) != 0 && (_bInput ? _ibfB && !_readingB : _obfB && !_writingB);
    }

    private void BeginRead(int register)
    {
        if (!IsInputHandshake(register)) return;
        if (register == Ppi8255Constants.PortA) _readingA = true;
        else _readingB = true;
        UpdateInterrupts(register == Ppi8255Constants.PortA ? Ppi8255Constants.ObserveA : Ppi8255Constants.ObserveB);
        Publish();
    }

    private void EndRead(int register)
    {
        if (!IsInputHandshake(register)) return;
        if (register == Ppi8255Constants.PortA) { _readingA = false; _ibfA = false; }
        else { _readingB = false; _ibfB = false; }
        UpdateInterrupts(register == Ppi8255Constants.PortA ? Ppi8255Constants.ObserveA : Ppi8255Constants.ObserveB);
        Publish();
    }

    private void BeginWrite(int register)
    {
        if (!IsOutputHandshake(register)) return;
        if (register == Ppi8255Constants.PortA) _writingA = true;
        else _writingB = true;
        UpdateInterrupts(register == Ppi8255Constants.PortA ? Ppi8255Constants.ObserveA : Ppi8255Constants.ObserveB);
        Publish();
    }

    private void SetResetBit(byte command)
    {
        var bit = (byte)(1 << ((command >> Ppi8255Constants.BitSelectionShift) & Ppi8255Constants.BitSelectionMask));
        var set = (command & Ppi8255Constants.BitSet) != 0;
        _outputC = set ? (byte)(_outputC | bit) : (byte)(_outputC & ~bit);
        byte groups = 0;
        if (IsInputHandshake(Ppi8255Constants.PortA))
        {
            if (bit == Ppi8255Constants.InputStrobeA) { _inteInputA = set; groups |= Ppi8255Constants.ObserveA; }
            if (bit == Ppi8255Constants.InputBufferA) { _ibfA = set; groups |= Ppi8255Constants.ObserveA; }
        }
        if (IsOutputHandshake(Ppi8255Constants.PortA))
        {
            if (bit == Ppi8255Constants.OutputAcknowledgeA) { _inteOutputA = set; groups |= Ppi8255Constants.ObserveA; }
            if (bit == Ppi8255Constants.OutputBufferA) { _obfA = set; groups |= Ppi8255Constants.ObserveA; }
        }
        if (_modeB == PpiMode.Strobed)
        {
            if (bit == Ppi8255Constants.HandshakeB) { _inteB = set; groups |= Ppi8255Constants.ObserveB; }
            if (bit == Ppi8255Constants.BufferB)
            {
                if (_bInput) _ibfB = set; else _obfB = set;
                groups |= Ppi8255Constants.ObserveB;
            }
        }
        UpdateInterrupts(groups);
        if (_modeA != PpiMode.Basic && bit == Ppi8255Constants.InterruptA) _intrA = set;
        if (_modeB == PpiMode.Strobed && bit == Ppi8255Constants.InterruptB) _intrB = set;
        Publish(Ppi8255Constants.ObserveC);
    }
}
