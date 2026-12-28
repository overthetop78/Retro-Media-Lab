using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Contracts;
using Cd4013BConstants = RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Constants.Cd4013BConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Services;

public sealed partial class Cd4013B
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Cd4013BConstants.StateVersion,
        Channels = _channels.Select(channel => new ChannelState
        {
            Frequency = channel.Frequency,
            Clocks = channel.Clocks,
            Data = channel.Data,
            ClockHigh = channel.ClockHigh,
            SetHigh = channel.SetHigh,
            ResetHigh = channel.ResetHigh,
            Logical = channel.Logical,
            Outputs = channel.Outputs,
            QDue = channel.QDue,
            NotQDue = channel.NotQDue,
        }).ToArray(),
        ClockDelay = _clockDelay,
        RiseDelay = _riseDelay,
        FallDelay = _fallDelay,
        Time = _time,
        Next = _next,
        PublishedNext = _publishedNext,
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
        if (s.Version != Cd4013BConstants.StateVersion ||
            s.ClockDelay != _clockDelay ||
            s.RiseDelay != _riseDelay ||
            s.FallDelay != _fallDelay ||
            s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        if (s.Channels is null || s.Channels.Length != _channels.Length) throw new InvalidDataException();
        for (var index = 0; index < _channels.Length; index++)
        {
            var saved = s.Channels[index];
            if (saved is null || saved.Frequency != _channels[index].Frequency) throw new InvalidDataException();
        }
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        for (var index = 0; index < _channels.Length; index++)
        {
            var saved = s.Channels[index];
            var channel = _channels[index];
            channel.Clocks = saved.Clocks;
            channel.Data = saved.Data;
            channel.ClockHigh = saved.ClockHigh;
            channel.SetHigh = saved.SetHigh;
            channel.ResetHigh = saved.ResetHigh;
            channel.Logical = saved.Logical;
            channel.Outputs = saved.Outputs;
            channel.QDue = saved.QDue;
            channel.NotQDue = saved.NotQDue;
        }

        _time = s.Time;
        _next = s.Next;
        _publishedNext = s.PublishedNext;
        _resolving = s.Resolving;
    }
}
