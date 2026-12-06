namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

internal enum Acb4000FormatChannelPhase
{
    Idle,
    WaitForIndex,
    Gap,
    IdPreamble,
    Id,
    DataPreamble,
    Data,
    PostData,
    Tail,
    Complete
}
