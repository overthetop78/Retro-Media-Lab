using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000ParameterChannel
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] flags { get; init; }
        public required Acb4000DriveParameters previous { get; init; }
        public required bool active { get; init; }
        public required bool reading { get; init; }
        public required bool indexLevel { get; init; }
        public required int count { get; init; }
        public required int physicalOrdinal { get; init; }
        public required int idCheckAttempts { get; init; }
        public required uint lastIdSequence { get; init; }
        public required uint firstLogicalAddress { get; init; }
        public required bool sequentialLayout { get; init; }
        public required bool Complete { get; init; }
        public required bool FormatValid { get; init; }
        public required Acb4000DriveParameters Parameters { get; init; }
        public required bool SequentialLayout { get; init; }
    }
}
