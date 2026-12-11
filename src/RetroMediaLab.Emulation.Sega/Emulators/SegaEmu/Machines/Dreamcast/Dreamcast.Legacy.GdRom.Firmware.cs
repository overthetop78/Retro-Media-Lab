using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

/// <summary>GD-ROM system calls supplied by the built-in bootstrap firmware.</summary>
internal sealed class DreamcastGdRomFirmware(Sh4 cpu, SegaGdRomDrive drive, SegaGdRomDma dma)
{
    private const uint ReadDma = 0x11;
    private const uint InitializeDrive = 0x18;
    private const uint RequestMode = 0x1E;
    private const uint SetMode = 0x1F;
    private const uint GetVersion = 0x28;
    private const uint Inactive = 0;
    private const uint Processing = 1;
    private const uint Completed = 2;
    private const uint Failure = uint.MaxValue;
    private static ReadOnlySpan<byte> DriverVersion => "GDC Version 1.10 1999-03-31\u0002"u8;

    private uint _nextId = 1;
    private uint _activeId;
    private uint _command;
    private uint _resultAddress;
    private int _firstFrame;
    private int _sectorCount;
    private uint _transferredBytes;
    private bool _dmaStarted;
    private (byte Key, byte AdditionalCode) _sense;
    private ushort _standbyTime;
    private byte _readFlags;
    private byte _retryCount;
    private uint _status;

    internal uint Invoke(ReadOnlySpan<uint> registers)
    {
        if (registers[6] != 0)
            throw new NotSupportedException($"Unsupported Dreamcast GD-ROM firmware superfunction {registers[6]:X8}.");

        return registers[7] switch
        {
            0 => SendCommand(registers[4], registers[5]),
            1 => CheckCommand(registers[4], registers[5]),
            2 => ProcessCommand(),
            3 => Initialize(),
            4 => GetDriveStatus(registers[4]),
            5 => AcknowledgeDmaCompletion(registers[4]),
            _ => throw new NotSupportedException($"Unsupported Dreamcast GD-ROM firmware function {registers[7]:X8}.")
        };
    }

    private uint AcknowledgeDmaCompletion(uint callback)
    {
        if (callback != 0)
            throw new NotSupportedException($"Unsupported Dreamcast GD-ROM DMA callback at {callback:X8}.");

        dma.AcknowledgeInterrupt();
        return 0;
    }

    private uint SendCommand(uint command, uint parameters)
    {
        if (_status != Inactive)
            return Failure;
        switch (command)
        {
            case ReadDma:
                _firstFrame = (int)(cpu.ReadOperand32(parameters) & 0xFFFFFF);
                _sectorCount = unchecked((int)cpu.ReadOperand32(parameters + 4));
                _resultAddress = cpu.ReadOperand32(parameters + 8);
                break;
            case InitializeDrive:
                break;
            case RequestMode:
            case GetVersion:
                _resultAddress = cpu.ReadOperand32(parameters);
                break;
            case SetMode:
                _standbyTime = (ushort)cpu.ReadOperand32(parameters + 4);
                _readFlags = (byte)cpu.ReadOperand32(parameters + 8);
                _retryCount = (byte)cpu.ReadOperand32(parameters + 12);
                break;
            default:
                throw new NotSupportedException($"Unsupported Dreamcast GD-ROM firmware command {command:X8}.");
        }

        _command = command;
        _transferredBytes = 0;
        _sense = default;
        _activeId = _nextId;
        _nextId = _nextId == int.MaxValue ? 1 : _nextId + 1;
        _status = Processing;
        return _activeId;
    }

    private uint ProcessCommand()
    {
        if (_status != Processing)
            return 0;

        switch (_command)
        {
            case ReadDma:
                if (_dmaStarted || _sectorCount != 0)
                {
                    AdvanceReadDma();
                    return 0;
                }
                break;
            case InitializeDrive:
                drive.Reset();
                break;
            case SetMode:
                drive.SetReadMode(_standbyTime, _readFlags, _retryCount);
                _transferredBytes = 10;
                break;
            case RequestMode:
                var mode = drive.ReadModeSettings;
                cpu.WriteOperand32(_resultAddress, mode.Speed);
                cpu.WriteOperand32(_resultAddress + 4, mode.StandbyTime);
                cpu.WriteOperand32(_resultAddress + 8, mode.ReadFlags);
                cpu.WriteOperand32(_resultAddress + 12, mode.RetryCount);
                _transferredBytes = 10;
                break;
            case GetVersion:
                ReadOnlySpan<byte> version = DriverVersion;
                for (int i = 0; i < version.Length; i++)
                    cpu.WriteOperand8(_resultAddress + (uint)i, version[i]);
                break;
        }
        _status = Completed;
        return 0;
    }

    private void AdvanceReadDma()
    {
        if (!_dmaStarted)
        {
            _dmaStarted = dma.TryStartFirmwareRead(_resultAddress, _firstFrame, _sectorCount);
            if (!_dmaStarted)
            {
                _sense = drive.Sense is { Key: > 0 } sense ? sense : ((byte)5, (byte)0x24);
                _status = Failure;
            }
            return;
        }

        _transferredBytes = dma.TransferredBytes;
        if (dma.IsActive)
            return;

        _dmaStarted = false;
        if (_transferredBytes == (uint)_sectorCount * 2048)
            _status = Completed;
        else
        {
            _sense = drive.Sense is { Key: > 0 } sense ? sense : ((byte)0x0B, (byte)0);
            _status = Failure;
        }
    }

    private uint CheckCommand(uint id, uint result)
    {
        if (id == _activeId && _dmaStarted)
            AdvanceReadDma();
        uint status = id == _activeId ? _status : Inactive;
        if (result != 0)
        {
            cpu.WriteOperand32(result, status == Failure ? _sense.Key : 0u);
            cpu.WriteOperand32(result + 4, status == Failure ? _sense.AdditionalCode : 0u);
            cpu.WriteOperand32(result + 8, status == Inactive ? 0u : _transferredBytes);
            cpu.WriteOperand32(result + 12, 0);
        }
        if (status is Completed or Failure)
            _status = Inactive;
        return status;
    }

    private uint Initialize()
    {
        if (_dmaStarted)
        {
            dma.Cancel();
            drive.Reset();
            _dmaStarted = false;
        }
        _status = Inactive;
        return 0;
    }

    private uint GetDriveStatus(uint result)
    {
        cpu.WriteOperand32(result, drive.HasDisc ? 1u : 7u);
        cpu.WriteOperand32(result + 4, drive.HasDisc ? 0x80u : 0u);
        return 0;
    }
}
