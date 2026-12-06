namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

internal enum Acb4000Stage
{
    Idle,
    Command,
    DataIn,
    DataOut,
    Verify,
    Read,
    SearchData,
    WriteSearch,
    Write,
    Format,
    Positioning,
    Parameters,
    Status,
    Message
}
