using System.IO;
using System.Text.Json;
using Vdu80CharacterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Constants.Vdu80CharacterConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Services;
using RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;

public sealed partial class Vdu80CharacterGenerator
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Vdu80CharacterConstants.StateVersion,
        RepresentingCharacter = _representingCharacter,
        TimeNanoseconds = _timeNanoseconds,
        Fraction = _fraction,
        RomDeadline = _romDeadline,
        LoadDeadline = _loadDeadline,
        DisplayDeadline = _displayDeadline,
        CursorDeadline = _cursorDeadline,
        NextDeadline = _nextDeadline,
        DotClockHigh = _dotClockHigh,
        CharacterClockHigh = _characterClockHigh,
        Latch = _latch.SaveContext(),
        Serializer = _serializer.SaveContext(),
        Rom = _rom.SaveContext(),
        CursorCircuit = _cursorCircuit.SaveContext(),
        CharacterData = _characterData,
        RasterAddress = _rasterAddress,
        LatchedData = _latchedData,
        DisplayInput = _displayInput,
        DelayedDisplay = _delayedDisplay,
        DisplayKnown = _displayKnown,
        DisplayHigh = _displayHigh,
        SerialKnown = _serialKnown,
        SerialHigh = _serialHigh,
        VideoWhite = _videoWhite,
        Cursor = _cursor,
        Inverted = _inverted,
        StableClockCandidate = _stableClockCandidate,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Vdu80CharacterConstants.StateVersion ||
            s.Latch is null || !_latch.CanLoadContext(s.Latch) ||
            s.Serializer is null || !_serializer.CanLoadContext(s.Serializer) ||
            s.Rom is null || !_rom.CanLoadContext(s.Rom) ||
            s.CursorCircuit is null || !_cursorCircuit.CanLoadContext(s.CursorCircuit)) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _representingCharacter = s.RepresentingCharacter;
        _timeNanoseconds = s.TimeNanoseconds;
        _fraction = s.Fraction;
        _romDeadline = s.RomDeadline;
        _loadDeadline = s.LoadDeadline;
        _displayDeadline = s.DisplayDeadline;
        _cursorDeadline = s.CursorDeadline;
        _nextDeadline = s.NextDeadline;
        _dotClockHigh = s.DotClockHigh;
        _characterClockHigh = s.CharacterClockHigh;
        _latch.LoadContext(s.Latch);
        _serializer.LoadContext(s.Serializer);
        _rom.LoadContext(s.Rom);
        _cursorCircuit.LoadContext(s.CursorCircuit);
        _characterData = s.CharacterData;
        _rasterAddress = s.RasterAddress;
        _latchedData = s.LatchedData;
        _displayInput = s.DisplayInput;
        _delayedDisplay = s.DelayedDisplay;
        _displayKnown = s.DisplayKnown;
        _displayHigh = s.DisplayHigh;
        _serialKnown = s.SerialKnown;
        _serialHigh = s.SerialHigh;
        _videoWhite = s.VideoWhite;
        _cursor = s.Cursor;
        _inverted = s.Inverted;
        _stableClockCandidate = s.StableClockCandidate;
    }
}
