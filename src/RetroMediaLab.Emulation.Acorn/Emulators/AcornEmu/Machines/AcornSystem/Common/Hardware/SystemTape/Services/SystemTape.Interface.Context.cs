using System.IO;
using System.Text.Json;
using SystemTapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Constants.SystemTapeConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Services;

public sealed partial class SystemTapeInterface
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemTapeConstants.StateVersion,
        Origin = _origin,
        Clock = _clock,
        ToneCounter = _toneCounter,
        ReceiveCounter = _receiveCounter,
        OutputBit = _outputBit,
        LatchedOutputBit = _latchedOutputBit,
        ComparatorHigh = _comparatorHigh,
        InputBit = _inputBit,
        PublishedOutput = _publishedOutput,
        PublishedPins = _publishedPins,
        ClockFrequency = ClockFrequency,
        NextClockEvent = NextClockEvent,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemTapeConstants.StateVersion ||
            s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _origin = s.Origin;
        _clock = s.Clock;
        _toneCounter = s.ToneCounter;
        _receiveCounter = s.ReceiveCounter;
        _outputBit = s.OutputBit;
        _latchedOutputBit = s.LatchedOutputBit;
        _comparatorHigh = s.ComparatorHigh;
        _inputBit = s.InputBit;
        _publishedOutput = s.PublishedOutput;
        _publishedPins = s.PublishedPins;
        NextClockEvent = s.NextClockEvent;
    }
}
