using System.IO;
using System.Text.Json;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847Timing
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Mc6847Constants.StateVersion, Component = nameof(Mc6847Timing),
            Clock = _clock,
            Graphics = _graphics,
            PresetLine = _presetLine,
            HalfClock = HalfClock,
            Scanline = Scanline,
            Field = Field,
            CharacterRow = CharacterRow,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Mc6847Constants.StateVersion || s.Component != nameof(Mc6847Timing) ||
            (uint)s.HalfClock >= Mc6847Constants.HalfClocksPerLine ||
            (uint)s.Scanline >= Mc6847Constants.LinesPerField ||
            (uint)s.CharacterRow >= Mc6847Constants.CharacterHeight ||
            s.Field < 0) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _clock = s.Clock;
        _graphics = s.Graphics;
        _presetLine = s.PresetLine;
        HalfClock = s.HalfClock;
        Scanline = s.Scanline;
        Field = s.Field;
        CharacterRow = s.CharacterRow;
    }
}
