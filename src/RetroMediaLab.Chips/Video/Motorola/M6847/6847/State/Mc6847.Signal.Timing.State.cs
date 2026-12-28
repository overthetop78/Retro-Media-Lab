using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847Timing
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required bool Clock { get; init; }
        public required bool Graphics { get; init; }
        public required bool PresetLine { get; init; }
        public required int HalfClock { get; init; }
        public required int Scanline { get; init; }
        public required long Field { get; init; }
        public required int CharacterRow { get; init; }
    }
}
