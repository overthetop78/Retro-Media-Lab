using System.IO;
using System.Text.Json;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

public sealed partial class Mc6847
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Mc6847Constants.StateVersion, Component = nameof(Mc6847),
            Timing = _timing.SaveContext(),
            Address = _address.SaveContext(),
            Pixels = _pixels.SaveContext(),
            Mode = _mode,
            DisplayPins = _displayPins,
            DisplayData = _displayData,
            DisplayRow = _displayRow,
            CellDot = _cellDot,
            DisplayValid = _displayValid,
            Generation = _generation,
            PendingData = _pendingData,
            PendingPins = _pendingPins,
            PendingRow = _pendingRow,
            PendingValid = _pendingValid,
            AddressPresented = _addressPresented,
            FetchCount = _fetchCount,
            NextFetchHalfClock = _nextFetchHalfClock,
            Data = Data,
            Colour = Colour,
            LuminanceMillivolts = LuminanceMillivolts,
            ChromaAMillivolts = ChromaAMillivolts,
            ChromaBMillivolts = ChromaBMillivolts,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Mc6847Constants.StateVersion || s.Component != nameof(Mc6847) ||
            s.Timing is null || !_timing.CanLoadContext(s.Timing) ||
            s.Address is null || !_address.CanLoadContext(s.Address) ||
            s.Pixels is null || !_pixels.CanLoadContext(s.Pixels) ||
            (uint)s.DisplayRow >= Mc6847Constants.CharacterHeight ||
            (uint)s.PendingRow >= Mc6847Constants.CharacterHeight ||
            s.CellDot < 0 || s.CellDot > 16 ||
            s.FetchCount < 0) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _timing.LoadContext(s.Timing);
        _address.LoadContext(s.Address);
        _pixels.LoadContext(s.Pixels);
        _mode = s.Mode;
        _displayPins = s.DisplayPins;
        _displayData = s.DisplayData;
        _displayRow = s.DisplayRow;
        _cellDot = s.CellDot;
        _displayValid = s.DisplayValid;
        _generation = s.Generation;
        _pendingData = s.PendingData;
        _pendingPins = s.PendingPins;
        _pendingRow = s.PendingRow;
        _pendingValid = s.PendingValid;
        _addressPresented = s.AddressPresented;
        _fetchCount = s.FetchCount;
        _nextFetchHalfClock = s.NextFetchHalfClock;
        Data = s.Data;
        Colour = s.Colour;
        LuminanceMillivolts = s.LuminanceMillivolts;
        ChromaAMillivolts = s.ChromaAMillivolts;
        ChromaBMillivolts = s.ChromaBMillivolts;
    }
}
