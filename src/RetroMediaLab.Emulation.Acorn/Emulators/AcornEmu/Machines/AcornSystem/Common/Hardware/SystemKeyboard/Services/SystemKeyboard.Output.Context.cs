using System.IO;
using System.Text.Json;
using SystemKeyboardOutputConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Constants.SystemKeyboardOutputConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Services;

public sealed partial class SystemKeyboardOutput
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemKeyboardOutputConstants.StateVersion,
        RepeatCircuit = _repeatCircuit.SaveContext(),
        RolloverClocks = _rolloverClocks,
        AnyKeyDown = _anyKeyDown,
        Repeat = _repeat,
        RestoreAt = _restoreAt,
        PublishedNext = _publishedNext,
        Changing = _changing,
        Data = Data,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemKeyboardOutputConstants.StateVersion ||
            s.RepeatCircuit is null || !_repeatCircuit.CanLoadContext(s.RepeatCircuit) ||
            s.RolloverClocks != _rolloverClocks) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _repeatCircuit.LoadContext(s.RepeatCircuit);
        _anyKeyDown = s.AnyKeyDown;
        _repeat = s.Repeat;
        _restoreAt = s.RestoreAt;
        _publishedNext = s.PublishedNext;
        _changing = s.Changing;
        Data = s.Data;
    }
}
