using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Interfaces;
using Sn74Ls374ContextConstants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Constants.Sn74Ls374ContextConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Services;

public sealed partial class Sn74Ls374
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Sn74Ls374ContextConstants.StateVersion,
        InputClockCount = _inputClockCount,
        ClockHigh = _clockHigh,
        DataInput = _dataInput,
        StoredData = _storedData,
        OutputControlHigh = _outputControlHigh,
        PublishedData = _publishedData,
        PublishedDriven = _publishedDriven,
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
        if (s.Version != Sn74Ls374ContextConstants.StateVersion) throw new InvalidDataException();
        if (s.ClockFrequency != ClockFrequency) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _inputClockCount = s.InputClockCount;
        _clockHigh = s.ClockHigh;
        _dataInput = s.DataInput;
        _storedData = s.StoredData;
        _outputControlHigh = s.OutputControlHigh;
        _publishedData = s.PublishedData;
        _publishedDriven = s.PublishedDriven;

    }
}
