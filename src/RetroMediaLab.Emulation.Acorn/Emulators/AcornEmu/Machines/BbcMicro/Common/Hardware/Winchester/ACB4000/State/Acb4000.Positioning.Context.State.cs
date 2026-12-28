using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000BusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using Acb4000PositioningConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PositioningConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000Positioning
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required int clockRate { get; init; }
        public required long period { get; init; }
        public required long delay { get; init; }
        public required int remaining { get; init; }
        public required bool calibrating { get; init; }
        public required Acb4000PositioningPhase Phase { get; init; }
        public required bool StepIssued { get; init; }
        public required bool DirectionIn { get; init; }
        public required byte Error { get; init; }
        public required int IssuedSteps { get; init; }
    }
}
