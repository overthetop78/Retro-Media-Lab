using Vdu80CursorCircuitContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Constants.Vdu80CursorCircuitContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;

public sealed partial class Vdu80CursorCircuit
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required double Threshold { get; init; }
        public required double VoltageAtChange { get; init; }
        public required long ChangedAt { get; init; }
        public required bool InputHigh { get; init; }
        public required long TimeNanoseconds { get; init; }
        public required long? NextEvent { get; init; }
        public required bool OutputHigh { get; init; }
        public required double DcGain { get; init; }
        public required double TimeConstantNanoseconds { get; init; }
    }
}
