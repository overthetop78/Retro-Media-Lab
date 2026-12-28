using SystemTapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Constants.SystemTapeConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Services;

public sealed partial class SystemTapeInterface
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long Origin { get; init; }
        public required long Clock { get; init; }
        public required int ToneCounter { get; init; }
        public required int ReceiveCounter { get; init; }
        public required bool OutputBit { get; init; }
        public required bool LatchedOutputBit { get; init; }
        public required bool ComparatorHigh { get; init; }
        public required bool InputBit { get; init; }
        public required bool PublishedOutput { get; init; }
        public required byte PublishedPins { get; init; }
        public required int ClockFrequency { get; init; }
        public required long NextClockEvent { get; init; }
    }
}
