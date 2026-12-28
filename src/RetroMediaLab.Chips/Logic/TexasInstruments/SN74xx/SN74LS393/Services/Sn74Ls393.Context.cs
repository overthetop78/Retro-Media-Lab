using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Contracts;
using System.Numerics;
using Sn74Ls393Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Constants.Sn74Ls393Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Services;

public sealed partial class Sn74Ls393
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls393Constants.StateVersion,
        Channels = _channels.Select(channel => new ChannelState
        {
            Frequency = channel.Frequency,
            Clocks = channel.Clocks,
            QaRises = channel.QaRises,
            RequestedQaClock = channel.RequestedQaClock,
            Period = channel.Period,
            HighDuration = channel.HighDuration,
            NextFall = channel.NextFall,
            LastFall = channel.LastFall,
            ClockHigh = channel.ClockHigh,
            ClearHigh = channel.ClearHigh,
            QdPatternActive = channel.QdPatternActive,
            Outputs = channel.Outputs,
            Observed = channel.Observed,
            EffectiveObserved = channel.EffectiveObserved,
            Due = channel.Due,
            Clearing = channel.Clearing,
            Pending = channel.Pending,
        }).ToArray(),
        PublishedOutputDeadline = _publishedOutputDeadline,
        ToggleDelays = _toggleDelays,
        MaximumRippleNanoseconds = _maximumRippleNanoseconds,
        ClearNanoseconds = _clearNanoseconds,
        UpperRippleNanoseconds = _upperRippleNanoseconds,
        Resolving = _resolving,
        NextEvent = _nextEvent,
        PublishedDeadline = _publishedDeadline,
        Timing = Timing,
        TimeNanoseconds = _timeNanoseconds,
        PeriodicChannels = _periodicChannels,
        AdvancingPeriodic = _advancingPeriodic,
        UpdatingQdPatterns = _updatingQdPatterns,
        QdPendingPatterns = _qdPendingPatterns,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls393Constants.StateVersion ||
            s.ToggleDelays is null || s.ToggleDelays.Length != _toggleDelays.Length ||
            s.MaximumRippleNanoseconds != _maximumRippleNanoseconds ||
            s.ClearNanoseconds != _clearNanoseconds ||
            s.UpperRippleNanoseconds != _upperRippleNanoseconds ||
            s.Timing is null || !JsonSerializer.SerializeToUtf8Bytes(s.Timing).AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(Timing))) throw new InvalidDataException();
        if (s.Channels is null || s.Channels.Length != _channels.Length) throw new InvalidDataException();
        for (var index = 0; index < _channels.Length; index++)
        {
            var saved = s.Channels[index];
            if (saved is null || saved.Frequency != _channels[index].Frequency || saved.Due is null || saved.Due.Length != _channels[index].Due.Length) throw new InvalidDataException();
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
            channel.QaRises = saved.QaRises;
            channel.RequestedQaClock = saved.RequestedQaClock;
            channel.Period = saved.Period;
            channel.HighDuration = saved.HighDuration;
            channel.NextFall = saved.NextFall;
            channel.LastFall = saved.LastFall;
            channel.ClockHigh = saved.ClockHigh;
            channel.ClearHigh = saved.ClearHigh;
            channel.QdPatternActive = saved.QdPatternActive;
            channel.Outputs = saved.Outputs;
            channel.Observed = saved.Observed;
            channel.EffectiveObserved = saved.EffectiveObserved;
            saved.Due.CopyTo(channel.Due, 0);
            channel.Clearing = saved.Clearing;
            channel.Pending = saved.Pending;
        }

        _publishedOutputDeadline = s.PublishedOutputDeadline;
        s.ToggleDelays.CopyTo(_toggleDelays, 0);
        _resolving = s.Resolving;
        _nextEvent = s.NextEvent;
        _publishedDeadline = s.PublishedDeadline;
        _timeNanoseconds = s.TimeNanoseconds;
        _periodicChannels = s.PeriodicChannels;
        _advancingPeriodic = s.AdvancingPeriodic;
        _updatingQdPatterns = s.UpdatingQdPatterns;
        _qdPendingPatterns = s.QdPendingPatterns;
    }
}
