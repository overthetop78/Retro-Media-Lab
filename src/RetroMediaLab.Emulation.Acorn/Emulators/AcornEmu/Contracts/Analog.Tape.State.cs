using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;

internal sealed record AnalogTapeState
{
    public required int Clock { get; init; }
    public required TapeSignalMode Mode { get; init; }
    public required EmulationTapeSignal? Signal { get; init; }
    public required EmulationTapeSettings Settings { get; init; }
    public required short[]? Recorded { get; init; }
    public required int Position { get; init; }
    public required long SamplePhase { get; init; }
    public required int EdgeTicks { get; init; }
    public required bool InputLevel { get; init; }
    public required bool HasLevel { get; init; }
    public required bool PublishedInputSignal { get; init; }
    public required bool OutputBit { get; init; }
    public required bool OutputLevel { get; init; }
    public required int OutputPhase { get; init; }
    public required bool Writable { get; init; }
    public required int? SeekTarget { get; init; }
    public required long Latency { get; init; }
    public required EmulationTapeCommand? Operation { get; init; }
    public required EmulationTapeState State { get; init; }
    public required bool InputBit { get; init; }
    public required bool HasChanges { get; init; }
}
