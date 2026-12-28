using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847DataPath
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required byte[] CharactersHash { get; init; }
        public required ulong Pixels { get; init; }
        public required int PixelCount { get; init; }
        public required int BytesPerLine { get; init; }
        public required int RowsPerMemoryLine { get; init; }
    }
}
