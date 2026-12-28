using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Interfaces;
using Sn74S163Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Constants.Sn74S163Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

public sealed partial class Sn74S163
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74S163Constants.StateVersion,
        ClearHigh = _clearHigh,
        LoadHigh = _loadHigh,
        EnableP = _enableP,
        EnableTMask = _enableTMask,
        Data = _data,
        PublishedOutputs = _publishedOutputs,
        ClockPending = _clockPending,
        CapturedCount = _capturedCount,
        InputClockCount = _inputClockCount,
        ClockHigh = _clockHigh,
        Count = _count,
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
        if (s.Version != Sn74S163Constants.StateVersion) throw new InvalidDataException();
        if (s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _clearHigh = s.ClearHigh;
        _loadHigh = s.LoadHigh;
        _enableP = s.EnableP;
        _enableTMask = s.EnableTMask;
        _data = s.Data;
        _publishedOutputs = s.PublishedOutputs;
        _clockPending = s.ClockPending;
        _capturedCount = s.CapturedCount;
        _inputClockCount = s.InputClockCount;
        _clockHigh = s.ClockHigh;
        _count = s.Count;

    }
}
