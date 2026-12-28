using System.IO;
using System.Text.Json;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847AddressCounter
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Mc6847Constants.StateVersion, Component = nameof(Mc6847AddressCounter),
            Vertical = _vertical,
            Horizontal = _horizontal,
            Row = _row,
            Mode = _mode,
            MemorySelect = MemorySelect,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Mc6847Constants.StateVersion || s.Component != nameof(Mc6847AddressCounter) ||
            s.Vertical < 0 || s.Vertical > Mc6847Constants.AddressMask ||
            s.Horizontal < 0 || s.Horizontal >= 32 ||
            s.Row < 0 || s.Row >= Mc6847Constants.CharacterHeight) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _vertical = s.Vertical;
        _horizontal = s.Horizontal;
        _row = s.Row;
        _mode = s.Mode;
        MemorySelect = s.MemorySelect;
    }
}
