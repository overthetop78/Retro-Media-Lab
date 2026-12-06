namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

public enum Acb4000PositioningPhase
{
    Idle,
    InitialCheck,
    SeekSteps,
    LeaveTrackZero,
    WaitForExcursion,
    SearchTrackZero,
    WaitForTrackZeroStep,
    Complete
}
