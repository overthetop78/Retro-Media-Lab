using System.IO;
using System.Text.Json;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Contracts;
using Sn74Ls00Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Constants.Sn74Ls00Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Services;

public sealed partial class Sn74Ls00
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls00Constants.StateVersion,
        Due = _due,
        Rise = _rise,
        Fall = _fall,
        Unknown = _unknown,
        A = _a,
        B = _b,
        Outputs = _outputs,
        Targets = _targets,
        Time = _time,
        Next = _next,
        PublishedNext = _publishedNext,
        Pending = _pending,
        Observed = _observed,
        Resolving = _resolving,
        Timing = Timing,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls00Constants.StateVersion ||
            s.Due is null || s.Due.Length != _due.Length) throw new InvalidDataException();
        if (s.Rise != _rise) throw new InvalidDataException();
        if (s.Fall != _fall) throw new InvalidDataException();
        if (s.Unknown != _unknown) throw new InvalidDataException();
        if (s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.Due.CopyTo(_due, 0);



        _a = s.A;
        _b = s.B;
        _outputs = s.Outputs;
        _targets = s.Targets;
        _time = s.Time;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _pending = s.Pending;
        _observed = s.Observed;
        _resolving = s.Resolving;

    }
}
