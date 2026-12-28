using System.IO;
using System.Text.Json;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847DataPath
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Mc6847Constants.StateVersion, Component = nameof(Mc6847DataPath),
            CharactersHash = System.Security.Cryptography.SHA256.HashData(_characters),
            Pixels = Pixels,
            PixelCount = PixelCount,
            BytesPerLine = BytesPerLine,
            RowsPerMemoryLine = RowsPerMemoryLine,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Mc6847Constants.StateVersion || s.Component != nameof(Mc6847DataPath) ||
            s.CharactersHash is null || !s.CharactersHash.AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(_characters)) ||
            s.PixelCount is not (8 or 16) ||
            s.BytesPerLine is not (16 or 32) ||
            s.RowsPerMemoryLine < 1 || s.RowsPerMemoryLine > Mc6847Constants.CharacterHeight) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        Pixels = s.Pixels;
        PixelCount = s.PixelCount;
        BytesPerLine = s.BytesPerLine;
        RowsPerMemoryLine = s.RowsPerMemoryLine;
    }
}
