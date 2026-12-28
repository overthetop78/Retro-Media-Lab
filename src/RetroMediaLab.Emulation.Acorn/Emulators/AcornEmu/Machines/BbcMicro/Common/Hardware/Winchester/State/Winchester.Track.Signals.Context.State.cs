using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class WinchesterTrackSignals
{
    private sealed class CursorContext
    {
        public required int MediaIndex { get; init; }
        public required int cylinder { get; init; }
        public required int head { get; init; }
        public required uint[] pulses { get; init; }
        public required int next { get; init; }
        public required uint previousPhase { get; init; }
    }
    private sealed class DriveContext
    {
        public required int MediaIndex { get; init; }
        public required ulong Settle { get; init; }
        public required bool Reading { get; init; }
        public required bool Writing { get; init; }
        public required bool InputsChanged { get; init; }
        public required bool StepPending { get; init; }
        public required bool DirectionIn { get; init; }
    }
    private sealed class ContextState
    {
        public required CursorContext[] Cursors { get; init; }
        public required DriveContext[] Drives { get; init; }
        public required uint[] Written { get; init; }
        public required int WritingMedia { get; init; }
        public required int Version { get; init; }
        public required uint ownerClock { get; init; }
        public required uint[] rotation { get; init; }
        public required ulong ownerFraction { get; init; }
        public required ulong time { get; init; }
        public required int writingCylinder { get; init; }
        public required int writingHead { get; init; }
        public required int writingUnit { get; init; }
        public required uint writingPhase { get; init; }
        public required ulong writeStart { get; init; }
        public required bool reading { get; init; }
        public required int readUnit { get; init; }
        public required int selectedUnit { get; init; }
        public required int selectedHead { get; init; }
        public required int selectedCylinder { get; init; }
        public required int selectedWriteHead { get; init; }
        public required bool readGate { get; init; }
        public required bool writeGate { get; init; }
        public required bool activityChanged { get; init; }
        public required bool refreshDrives { get; init; }
        public required bool mechanicsPending { get; init; }
        public required bool stepsPending { get; init; }
    }
}
