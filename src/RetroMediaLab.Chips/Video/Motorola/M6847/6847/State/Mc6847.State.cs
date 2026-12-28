using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

public sealed partial class Mc6847
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required byte[] Timing { get; init; }
        public required byte[] Address { get; init; }
        public required byte[] Pixels { get; init; }
        public required Mc6847Mode Mode { get; init; }
        public required Mc6847Mode DisplayPins { get; init; }
        public required byte DisplayData { get; init; }
        public required int DisplayRow { get; init; }
        public required int CellDot { get; init; }
        public required bool DisplayValid { get; init; }
        public required int Generation { get; init; }
        public required byte PendingData { get; init; }
        public required Mc6847Mode PendingPins { get; init; }
        public required int PendingRow { get; init; }
        public required bool PendingValid { get; init; }
        public required bool AddressPresented { get; init; }
        public required int FetchCount { get; init; }
        public required int NextFetchHalfClock { get; init; }
        public required byte Data { get; init; }
        public required Mc6847Colour Colour { get; init; }
        public required int LuminanceMillivolts { get; init; }
        public required int ChromaAMillivolts { get; init; }
        public required int ChromaBMillivolts { get; init; }
    }
}
