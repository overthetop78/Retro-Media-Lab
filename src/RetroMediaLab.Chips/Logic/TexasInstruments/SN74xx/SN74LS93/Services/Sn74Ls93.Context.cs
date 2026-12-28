using System.IO;
using System.Text.Json;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Contracts;
using Sn74Ls93Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Constants.Sn74Ls93Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Services;

public sealed partial class Sn74Ls93
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls93Constants.StateVersion,
        Frequency = _frequency,
        Counts = _counts,
        Due = _due,
        Rise = _rise,
        Fall = _fall,
        Clocks = _clocks,
        Resets = _resets,
        Outputs = _outputs,
        Targets = _targets,
        Pending = _pending,
        Clearing = _clearing,
        Observed = _observed,
        Time = _time,
        Next = _next,
        PublishedNext = _publishedNext,
        Resolving = _resolving,
        Timing = Timing,
        InputPeriod = _inputPeriod,
        InputHigh = _inputHigh,
        InputFall = _inputFall,
        LastInputFall = _lastInputFall,
        PeriodicInputs = _periodicInputs,
        AdvancingPeriodic = _advancingPeriodic,
        QaPatternActive = _qaPatternActive,
        PublishedOutput = _publishedOutput,
        GroupObservedIntervals = _groupObservedIntervals,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls93Constants.StateVersion ||
            s.Frequency is null || s.Frequency.Length != _frequency.Length ||
            !s.Frequency.AsSpan().SequenceEqual(_frequency) ||
            s.Counts is null || s.Counts.Length != _counts.Length ||
            s.Due is null || s.Due.Length != _due.Length ||
            s.Rise is null || s.Rise.Length != _rise.Length ||
            !s.Rise.AsSpan().SequenceEqual(_rise) ||
            s.Fall is null || s.Fall.Length != _fall.Length ||
            !s.Fall.AsSpan().SequenceEqual(_fall) ||
            s.InputPeriod is null || s.InputPeriod.Length != _inputPeriod.Length ||
            s.InputHigh is null || s.InputHigh.Length != _inputHigh.Length ||
            s.InputFall is null || s.InputFall.Length != _inputFall.Length ||
            s.LastInputFall is null || s.LastInputFall.Length != _lastInputFall.Length) throw new InvalidDataException();
        if (s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.Counts.CopyTo(_counts, 0);
        s.Due.CopyTo(_due, 0);
        _clocks = s.Clocks;
        _resets = s.Resets;
        _outputs = s.Outputs;
        _targets = s.Targets;
        _pending = s.Pending;
        _clearing = s.Clearing;
        _observed = s.Observed;
        _time = s.Time;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _resolving = s.Resolving;

        s.InputPeriod.CopyTo(_inputPeriod, 0);
        s.InputHigh.CopyTo(_inputHigh, 0);
        s.InputFall.CopyTo(_inputFall, 0);
        s.LastInputFall.CopyTo(_lastInputFall, 0);
        _periodicInputs = s.PeriodicInputs;
        _advancingPeriodic = s.AdvancingPeriodic;
        _qaPatternActive = s.QaPatternActive;
        _publishedOutput = s.PublishedOutput;
        _groupObservedIntervals = s.GroupObservedIntervals;
    }
}
