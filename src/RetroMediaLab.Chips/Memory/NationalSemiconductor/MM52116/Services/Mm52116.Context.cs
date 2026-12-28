using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Interfaces;
using Mm52116Constants = RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Constants.Mm52116Constants;
namespace RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services;

public sealed partial class Mm52116
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Mm52116Constants.StateVersion,
        Contents = _contents,
        TimeNanoseconds = _timeNanoseconds,
        Address = _address,
        ChipSelectLevels = _chipSelectLevels,
        DecodedData = _decodedData,
        DataReadyAt = _dataReadyAt,
        DriveReadyAt = _driveReadyAt,
        DriveTarget = _driveTarget,
        OutputsDriven = _outputsDriven,
        PublishedData = _publishedData,
        PublishedDriven = _publishedDriven,
        NextEvent = _nextEvent,
        AddressAccessNanoseconds = AddressAccessNanoseconds,
        SelectAccessNanoseconds = SelectAccessNanoseconds,
        OutputDisableNanoseconds = OutputDisableNanoseconds,
        ActiveSelectLevels = ActiveSelectLevels,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Mm52116Constants.StateVersion ||
            s.Contents is null || s.Contents.Length != _contents.Length ||
            !s.Contents.AsSpan().SequenceEqual(_contents)) throw new InvalidDataException();
        if (s.AddressAccessNanoseconds != AddressAccessNanoseconds) throw new InvalidDataException();
        if (s.SelectAccessNanoseconds != SelectAccessNanoseconds) throw new InvalidDataException();
        if (s.OutputDisableNanoseconds != OutputDisableNanoseconds) throw new InvalidDataException();
        if (s.ActiveSelectLevels != ActiveSelectLevels) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _timeNanoseconds = s.TimeNanoseconds;
        _address = s.Address;
        _chipSelectLevels = s.ChipSelectLevels;
        _decodedData = s.DecodedData;
        _dataReadyAt = s.DataReadyAt;
        _driveReadyAt = s.DriveReadyAt;
        _driveTarget = s.DriveTarget;
        _outputsDriven = s.OutputsDriven;
        _publishedData = s.PublishedData;
        _publishedDriven = s.PublishedDriven;
        _nextEvent = s.NextEvent;




    }
}
