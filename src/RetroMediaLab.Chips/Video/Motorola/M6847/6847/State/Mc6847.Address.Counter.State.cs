using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

internal sealed partial class Mc6847AddressCounter
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required int Vertical { get; init; }
        public required int Horizontal { get; init; }
        public required int Row { get; init; }
        public required Mc6847Mode Mode { get; init; }
        public required bool MemorySelect { get; init; }
    }
}
