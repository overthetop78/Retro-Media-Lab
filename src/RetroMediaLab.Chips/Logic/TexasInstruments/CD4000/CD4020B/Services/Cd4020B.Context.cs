using System.IO;
using System.Text.Json;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Contracts;
using Cd4020BConstants = RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Constants.Cd4020BConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Services;

public sealed partial class Cd4020B
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Cd4020BConstants.StateVersion,
        Due = _due,
        FirstStageDelay = _firstStageDelay,
        StageDelay = _stageDelay,
        ResetDelay = _resetDelay,
        FullRipple = _fullRipple,
        Time = _time,
        Clocks = _clocks,
        ClockHigh = _clockHigh,
        ResetHigh = _resetHigh,
        Levels = _levels,
        Targets = _targets,
        Resetting = _resetting,
        Pending = _pending,
        Observed = _observed,
        EffectiveObserved = _effectiveObserved,
        Next = _next,
        PublishedNext = _publishedNext,
        Resolving = _resolving,
        Timing = Timing,
        ClockFrequency = ClockFrequency,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Cd4020BConstants.StateVersion ||
            s.Due is null || s.Due.Length != _due.Length) throw new InvalidDataException();
        if (s.FirstStageDelay != _firstStageDelay) throw new InvalidDataException();
        if (s.StageDelay != _stageDelay) throw new InvalidDataException();
        if (s.ResetDelay != _resetDelay) throw new InvalidDataException();
        if (s.FullRipple != _fullRipple) throw new InvalidDataException();
        if (s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        if (s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.Due.CopyTo(_due, 0);




        _time = s.Time;
        _clocks = s.Clocks;
        _clockHigh = s.ClockHigh;
        _resetHigh = s.ResetHigh;
        _levels = s.Levels;
        _targets = s.Targets;
        _resetting = s.Resetting;
        _pending = s.Pending;
        _observed = s.Observed;
        _effectiveObserved = s.EffectiveObserved;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _resolving = s.Resolving;


    }
}
