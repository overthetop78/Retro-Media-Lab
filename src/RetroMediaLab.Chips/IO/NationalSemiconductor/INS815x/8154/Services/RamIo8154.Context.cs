using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Enums;
using RamIoConstants = RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Constants.RamIoConstants;
namespace RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Services;

public sealed partial class RamIo8154
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = RamIoConstants.StateVersion,
        ReadActive = _readActive,
        WriteActive = _writeActive,
        ReadData = _readData,
        ReadAddress = _readAddress,
        WriteAddress = _writeAddress,
        ReadMemory = _readMemory,
        WriteMemory = _writeMemory,
        Ram = _ram,
        OutputA = _outputA,
        OutputB = _outputB,
        DirectionA = _directionA,
        DirectionB = _directionB,
        ResetHigh = _resetHigh,
        OperatingMode = _operatingMode,
        Mode = Mode,
        InputA = _inputA,
        StrobeHigh = _strobeHigh,
        Request = _request,
        Irq = _irq,
        PublishedA = _publishedA,
        PublishedB = _publishedB,
        PublishedMaskA = _publishedMaskA,
        PublishedMaskB = _publishedMaskB,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != RamIoConstants.StateVersion ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            !Enum.IsDefined(s.OperatingMode) ||
            (uint)s.ReadAddress > RamIoConstants.RamAddressMask ||
            (uint)s.WriteAddress > RamIoConstants.RamAddressMask) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _readActive = s.ReadActive;
        _writeActive = s.WriteActive;
        _readData = s.ReadData;
        _readAddress = s.ReadAddress;
        _writeAddress = s.WriteAddress;
        _readMemory = s.ReadMemory;
        _writeMemory = s.WriteMemory;
        s.Ram.CopyTo(_ram, 0);
        _outputA = s.OutputA;
        _outputB = s.OutputB;
        _directionA = s.DirectionA;
        _directionB = s.DirectionB;
        _resetHigh = s.ResetHigh;
        _operatingMode = s.OperatingMode;
        Mode = s.Mode;
        _inputA = s.InputA;
        _strobeHigh = s.StrobeHigh;
        _request = s.Request;
        _irq = s.Irq;
        _publishedA = s.PublishedA;
        _publishedB = s.PublishedB;
        _publishedMaskA = s.PublishedMaskA;
        _publishedMaskB = s.PublishedMaskB;
    }
}
