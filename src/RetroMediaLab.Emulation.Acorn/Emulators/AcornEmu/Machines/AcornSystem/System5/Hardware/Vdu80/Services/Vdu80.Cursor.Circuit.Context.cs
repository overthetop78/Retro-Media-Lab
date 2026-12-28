using System.IO;
using System.Text.Json;
using Vdu80CursorCircuitContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Constants.Vdu80CursorCircuitContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;

public sealed partial class Vdu80CursorCircuit
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Vdu80CursorCircuitContextConstants.StateVersion,
        Threshold = _threshold,
        VoltageAtChange = _voltageAtChange,
        ChangedAt = _changedAt,
        InputHigh = _inputHigh,
        TimeNanoseconds = _timeNanoseconds,
        NextEvent = _nextEvent,
        OutputHigh = _outputHigh,
        DcGain = DcGain,
        TimeConstantNanoseconds = TimeConstantNanoseconds,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Vdu80CursorCircuitContextConstants.StateVersion ||
            s.Threshold != _threshold ||
            s.DcGain != DcGain ||
            s.TimeConstantNanoseconds != TimeConstantNanoseconds ||
            !double.IsFinite(s.VoltageAtChange) ||
            s.TimeNanoseconds < 0 || s.ChangedAt > s.TimeNanoseconds) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _voltageAtChange = s.VoltageAtChange;
        _changedAt = s.ChangedAt;
        _inputHigh = s.InputHigh;
        _timeNanoseconds = s.TimeNanoseconds;
        _nextEvent = s.NextEvent;
        _outputHigh = s.OutputHigh;
    }
}
