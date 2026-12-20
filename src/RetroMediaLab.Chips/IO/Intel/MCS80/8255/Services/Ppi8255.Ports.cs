using RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Enums;
using Ppi8255Constants = RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Constants.Ppi8255Constants;

namespace RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services;

public sealed partial class Ppi8255
{
    private byte _publishedA = byte.MaxValue;
    private byte _publishedB = byte.MaxValue;
    private byte _publishedC = byte.MaxValue;
    private byte _maskA;
    private byte _maskB;
    private byte _maskC;
    private bool _publishedInterruptA;
    private bool _publishedInterruptB;

    private byte StatusC(bool includeEnables)
    {
        var value = 0;
        if (_modeA != PpiMode.Basic)
        {
            if (_intrA) value |= Ppi8255Constants.InterruptA;
            if (IsInputHandshake(Ppi8255Constants.PortA))
            {
                if (_ibfA) value |= Ppi8255Constants.InputBufferA;
                if (includeEnables && _inteInputA) value |= Ppi8255Constants.InputStrobeA;
            }
            if (IsOutputHandshake(Ppi8255Constants.PortA))
            {
                if (_obfA) value |= Ppi8255Constants.OutputBufferA;
                if (includeEnables && _inteOutputA) value |= Ppi8255Constants.OutputAcknowledgeA;
            }
        }
        if (_modeB == PpiMode.Strobed)
        {
            if (_intrB) value |= Ppi8255Constants.InterruptB;
            if (_bInput ? _ibfB : _obfB) value |= Ppi8255Constants.BufferB;
            if (includeEnables && _inteB) value |= Ppi8255Constants.HandshakeB;
        }
        return (byte)value;
    }

    private byte ReadC() => (byte)((_outputC & _freeC & ~_freeInputC)
        | ((ReadPortC?.Invoke() ?? _inputC) & _freeInputC)
        | (_modeA == PpiMode.Basic && _modeB == PpiMode.Basic ? 0 : StatusC(true)));

    private void PublishPortA()
    {
        var mask = PortADriveMask;
        var value = (byte)(_outputA | ~mask);
        var changed = _publishedA != value || _maskA != mask;
        _publishedA = value;
        _maskA = mask;
        if (changed) PortADriveChanged?.Invoke(value, mask);
        PortAPinsChanged?.Invoke(value);
    }

    private void PublishPortB()
    {
        var mask = PortBDriveMask;
        var value = (byte)(_outputB | ~mask);
        var changed = _publishedB != value || _maskB != mask;
        _publishedB = value;
        _maskB = mask;
        if (changed) PortBDriveChanged?.Invoke(value, mask);
        PortBPinsChanged?.Invoke(value);
    }

    private void PublishPortC()
    {
        // A GPIO byte write to C cannot alter A/B, modes or handshake state.
        // Keep the transaction callback even when no physical drive changes.
        var mask = PortCDriveMask;
        var value = (byte)((_outputC & _freeC & ~_freeInputC) | StatusC(false) | ~mask);
        var changed = _publishedC != value || _maskC != mask;
        _publishedC = value;
        _maskC = mask;
        if (changed) PortCDriveChanged?.Invoke(value, mask);
        PortCPinsChanged?.Invoke(value);
    }

    private void Publish(byte observe = 0)
    {
        var maskA = PortADriveMask;
        var maskB = PortBDriveMask;
        var maskC = PortCDriveMask;
        var valueA = (byte)(_outputA | ~maskA);
        var valueB = (byte)(_outputB | ~maskB);
        var valueC = (byte)((_outputC & _freeC & ~_freeInputC) | StatusC(false) | ~maskC);
        var changedA = valueA != _publishedA || maskA != _maskA;
        var changedB = valueB != _publishedB || maskB != _maskB;
        var changedC = valueC != _publishedC || maskC != _maskC;
        var interruptAChanged = _publishedInterruptA != _intrA;
        var interruptBChanged = _publishedInterruptB != _intrB;
        // Commit the complete pin state before any observer may read another port.
        _publishedA = valueA; _maskA = maskA;
        _publishedB = valueB; _maskB = maskB;
        _publishedC = valueC; _maskC = maskC;
        _publishedInterruptA = _intrA;
        _publishedInterruptB = _intrB;
        if (changedA) PortADriveChanged?.Invoke(valueA, maskA);
        if (changedB) PortBDriveChanged?.Invoke(valueB, maskB);
        if (changedC) PortCDriveChanged?.Invoke(valueC, maskC);
        if (changedA || (observe & Ppi8255Constants.ObserveA) != 0) PortAPinsChanged?.Invoke(valueA);
        if (changedB || (observe & Ppi8255Constants.ObserveB) != 0) PortBPinsChanged?.Invoke(valueB);
        if (changedC || (observe & Ppi8255Constants.ObserveC) != 0) PortCPinsChanged?.Invoke(valueC);
        if (interruptAChanged) InterruptAChanged?.Invoke(_intrA);
        if (interruptBChanged) InterruptBChanged?.Invoke(_intrB);
    }
}
