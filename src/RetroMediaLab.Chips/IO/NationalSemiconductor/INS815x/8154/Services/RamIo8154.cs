using RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Enums;
using RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Interfaces;
using RamIoConstants = RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Constants.RamIoConstants;

namespace RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Services;

/// <summary>National INS8154 static RAM and programmable ports, including strobed modes.
/// Board address decoding, external pulls and interrupt polarity conversion belong to the caller.</summary>
public sealed partial class RamIo8154 : IRamIo8154
{
    private readonly byte[] _ram = new byte[RamIoConstants.RamBytes];
    private byte _outputA;
    private byte _outputB;
    private byte _directionA;
    private byte _directionB;
    private bool _resetHigh = true;
    private RamIoMode _operatingMode = RamIoMode.Basic;

    public Func<byte>? ReadPortA { get; set; }
    public Func<byte>? ReadPortB { get; set; }
    public Action<byte>? PortAPinsChanged { get; set; }
    public Action<byte>? PortBPinsChanged { get; set; }
    public Action<byte, byte>? PortADriveChanged { get; set; }
    public Action<byte, byte>? PortBDriveChanged { get; set; }
    public Action<bool>? InterruptChanged { get; set; }
    public byte Mode { get; private set; } = RamIoConstants.BasicMode;
    public byte OutputA => _outputA;
    public byte OutputB => _outputB;
    public RamIoMode OperatingMode => _operatingMode;

    public void Reset()
    {
        // NRST does not clear the independent static RAM or change external pin levels.
        _outputA = _outputB = _directionA = _directionB = 0;
        _inputA = 0;
        _request = false;
        _readActive = _writeActive = false;
        Mode = RamIoConstants.BasicMode;
        _operatingMode = RamIoMode.Basic;
        PublishOutputs();
    }

    /// <summary>Physical NRST level. Low inhibits RAM and I/O bus transfers.</summary>
    public void SetReset(bool high)
    {
        if (_resetHigh == high) return;
        _resetHigh = high;
        if (!high) Reset();
    }

    public byte ReadRam(int address) => _resetHigh ? _ram[address & RamIoConstants.RamAddressMask] : byte.MaxValue;

    public void WriteRam(int address, byte value)
    {
        if (_resetHigh) _ram[address & RamIoConstants.RamAddressMask] = value;
    }

    /// <summary>Atomic bus read; released data lines are resolved to high by this convenience API.</summary>
    public byte ReadIo(int address)
    {
        address &= RamIoConstants.RamAddressMask;
        if (!_resetHigh) return byte.MaxValue;
        if (address == RamIoConstants.PortA)
        {
            var data = ReadA();
            if (_operatingMode == RamIoMode.StrobedInput) EndReadIo(address);
            return data;
        }
        if (address == RamIoConstants.PortB) return ReadB();
        var value = BeginReadIo(address) ?? byte.MaxValue;
        return value;
    }

    public void WriteIo(int address, byte value)
    {
        address &= RamIoConstants.RamAddressMask;
        BeginWriteIo(address, value);
        if (address == RamIoConstants.PortA && IsStrobedOutput) EndWriteIo(address);
    }

    private byte? BeginReadIo(int address)
    {
        if (!_resetHigh) return null;
        if (address == RamIoConstants.PortA) return ReadA();
        if (address == RamIoConstants.PortB) return ReadB();
        if (address >= RamIoConstants.FirstRegister) return null; // ODR/MDR are write-only, not zero-valued registers.
        var pins = (address & RamIoConstants.PortSelection) == 0 ? ReadA() : ReadB();
        return (pins & (1 << (address & RamIoConstants.BitAddressMask))) != 0 ? RamIoConstants.BitReadHigh : (byte)0;
    }

    private void EndReadIo(int address)
    {
        if (!_resetHigh || address != RamIoConstants.PortA || _operatingMode != RamIoMode.StrobedInput) return;
        _outputB &= unchecked((byte)~RamIoConstants.BufferFlag);
        _request = false;
        PublishOutputs();
    }

    private void BeginWriteIo(int address, byte value)
    {
        if (!_resetHigh) return;
        switch (address)
        {
            case RamIoConstants.PortA:
                _outputA = value;
                PublishPortA(true);
                return;
            case RamIoConstants.PortB:
                _outputB = _operatingMode == RamIoMode.Basic ? value
                    : (byte)((_outputB & RamIoConstants.HandshakeBits) | (value & ~RamIoConstants.HandshakeBits));
                break;
            case RamIoConstants.DirectionA:
                _directionA = value;
                PublishPortA(true);
                return;
            case RamIoConstants.DirectionB: _directionB = value; break;
            case RamIoConstants.Mode:
                Mode = value;
                _operatingMode = (value & RamIoConstants.StrobedMode) == 0 ? RamIoMode.Basic
                    : (value & RamIoConstants.OutputMode) == 0 ? RamIoMode.StrobedInput
                    : (value & RamIoConstants.ThreeStateMode) != 0 ? RamIoMode.StrobedOutputThreeState : RamIoMode.StrobedOutput;
                _request = IsStrobedOutput;
                if (_operatingMode != RamIoMode.Basic)
                    _outputB = IsStrobedOutput ? (byte)(_outputB | RamIoConstants.BufferFlag)
                        : (byte)(_outputB & ~RamIoConstants.BufferFlag);
                break;
            default:
                if (address >= RamIoConstants.FirstRegister) return;
                var bit = (byte)(1 << (address & RamIoConstants.BitAddressMask));
                var set = (address & RamIoConstants.SetBit) != 0;
                if ((address & RamIoConstants.PortSelection) == 0)
                {
                    _outputA = set ? (byte)(_outputA | bit) : (byte)(_outputA & ~bit);
                    PublishPortA(true);
                    return;
                }
                _outputB = set ? (byte)(_outputB | bit) : (byte)(_outputB & ~bit);
                break;
        }
        PublishOutputs(observeB: address != RamIoConstants.Mode);
    }

    private void EndWriteIo(int address)
    {
        if (!_resetHigh || address != RamIoConstants.PortA || !IsStrobedOutput) return;
        _outputB &= unchecked((byte)~RamIoConstants.BufferFlag);
        _request = false;
        PublishOutputs();
    }
}
