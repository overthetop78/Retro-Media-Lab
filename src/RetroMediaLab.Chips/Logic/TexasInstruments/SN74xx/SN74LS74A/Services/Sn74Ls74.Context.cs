using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Interfaces;
using Sn74Ls74Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Constants.Sn74Ls74Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Services;

public sealed partial class Sn74Ls74
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls74Constants.StateVersion,
        Channels = _channels.Select(channel => new ChannelState
        {
            Frequency = channel.Frequency,
            Clocks = channel.Clocks,
            ClockHigh = channel.ClockHigh,
            Data = channel.Data,
            PresetHigh = channel.PresetHigh,
            ClearHigh = channel.ClearHigh,
            Outputs = channel.Outputs,
        }).ToArray(),

    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Sn74Ls74Constants.StateVersion) throw new InvalidDataException();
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
            channel.ClockHigh = saved.ClockHigh;
            channel.Data = saved.Data;
            channel.PresetHigh = saved.PresetHigh;
            channel.ClearHigh = saved.ClearHigh;
            channel.Outputs = saved.Outputs;
        }


    }
}
