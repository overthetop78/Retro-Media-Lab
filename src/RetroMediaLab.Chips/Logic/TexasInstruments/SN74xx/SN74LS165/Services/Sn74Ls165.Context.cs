using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Interfaces;
using Sn74Ls165Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Constants.Sn74Ls165Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;

public sealed partial class Sn74Ls165
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls165Constants.StateVersion,
        InputClockCount = _inputClockCount,
        ShiftClockCount = _shiftClockCount,
        ClockHigh = _clockHigh,
        ClockInhibitHigh = _clockInhibitHigh,
        ShiftLoadHigh = _shiftLoadHigh,
        GatedClockHigh = _gatedClockHigh,
        ClockPending = _clockPending,
        ParallelData = _parallelData,
        ParallelKnownBits = _parallelKnownBits,
        SerialInput = _serialInput,
        Register = _register,
        KnownBits = _knownBits,
        PublishedOutput = _publishedOutput,
        ClockFrequency = ClockFrequency,
        StableShifts = _stableShifts,
        StableDeadlineValid = _stableDeadlineValid,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls165Constants.StateVersion) throw new InvalidDataException();
        if (s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _inputClockCount = s.InputClockCount;
        _shiftClockCount = s.ShiftClockCount;
        _clockHigh = s.ClockHigh;
        _clockInhibitHigh = s.ClockInhibitHigh;
        _shiftLoadHigh = s.ShiftLoadHigh;
        _gatedClockHigh = s.GatedClockHigh;
        _clockPending = s.ClockPending;
        _parallelData = s.ParallelData;
        _parallelKnownBits = s.ParallelKnownBits;
        _serialInput = s.SerialInput;
        _register = s.Register;
        _knownBits = s.KnownBits;
        _publishedOutput = s.PublishedOutput;

        _stableShifts = s.StableShifts;
        _stableDeadlineValid = s.StableDeadlineValid;
    }
}
