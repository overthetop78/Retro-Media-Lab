using RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Interfaces;
using Mm52116Constants = RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Constants.Mm52116Constants;
namespace RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services;

public sealed partial class Mm52116
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] Contents { get; init; }
        public required long TimeNanoseconds { get; init; }
        public required ushort Address { get; init; }
        public required byte ChipSelectLevels { get; init; }
        public required byte? DecodedData { get; init; }
        public required long? DataReadyAt { get; init; }
        public required long? DriveReadyAt { get; init; }
        public required bool DriveTarget { get; init; }
        public required bool OutputsDriven { get; init; }
        public required byte? PublishedData { get; init; }
        public required bool PublishedDriven { get; init; }
        public required long? NextEvent { get; init; }
        public required long AddressAccessNanoseconds { get; init; }
        public required long SelectAccessNanoseconds { get; init; }
        public required long OutputDisableNanoseconds { get; init; }
        public required byte ActiveSelectLevels { get; init; }
    }
}
