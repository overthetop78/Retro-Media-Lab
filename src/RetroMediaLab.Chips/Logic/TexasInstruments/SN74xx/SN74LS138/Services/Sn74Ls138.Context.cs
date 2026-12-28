using System.IO;
using System.Text.Json;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Enums;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Contracts;
using Sn74Ls138Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Constants.Sn74Ls138Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Services;

public sealed partial class Sn74Ls138
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls138Constants.StateVersion,
        Due = _due,
        Inputs = _inputs,
        InputKnown = _inputKnown,
        Levels = _levels,
        Known = _known,
        Targets = _targets,
        TargetKnown = _targetKnown,
        Pending = _pending,
        Observed = _observed,
        Time = _time,
        Next = _next,
        PublishedNext = _publishedNext,
        Resolving = _resolving,
        Timing = Timing,
        PublishedOutputNext = _publishedOutputNext,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls138Constants.StateVersion ||
            s.Due is null || s.Due.Length != _due.Length) throw new InvalidDataException();
        if (s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.Due.CopyTo(_due, 0);
        _inputs = s.Inputs;
        _inputKnown = s.InputKnown;
        _levels = s.Levels;
        _known = s.Known;
        _targets = s.Targets;
        _targetKnown = s.TargetKnown;
        _pending = s.Pending;
        _observed = s.Observed;
        _time = s.Time;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _resolving = s.Resolving;

        _publishedOutputNext = s.PublishedOutputNext;
    }
}
