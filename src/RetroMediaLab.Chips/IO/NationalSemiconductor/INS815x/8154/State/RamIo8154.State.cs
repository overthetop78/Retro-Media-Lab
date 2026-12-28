using RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Enums;
using RamIoConstants = RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Constants.RamIoConstants;
namespace RetroMediaLab.Chips.IO.NationalSemiconductor.INS815x.Chip8154.Services;

public sealed partial class RamIo8154
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool ReadActive { get; init; }
        public required bool WriteActive { get; init; }
        public required byte? ReadData { get; init; }
        public required int ReadAddress { get; init; }
        public required int WriteAddress { get; init; }
        public required bool ReadMemory { get; init; }
        public required bool WriteMemory { get; init; }
        public required byte[] Ram { get; init; }
        public required byte OutputA { get; init; }
        public required byte OutputB { get; init; }
        public required byte DirectionA { get; init; }
        public required byte DirectionB { get; init; }
        public required bool ResetHigh { get; init; }
        public required RamIoMode OperatingMode { get; init; }
        public required byte Mode { get; init; }
        public required byte InputA { get; init; }
        public required bool StrobeHigh { get; init; }
        public required bool Request { get; init; }
        public required bool Irq { get; init; }
        public required byte PublishedA { get; init; }
        public required byte PublishedB { get; init; }
        public required byte PublishedMaskA { get; init; }
        public required byte PublishedMaskB { get; init; }
    }
}
