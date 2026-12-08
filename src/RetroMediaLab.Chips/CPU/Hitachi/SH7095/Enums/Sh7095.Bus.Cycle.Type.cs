namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

public enum Sh7095BusCycleType : byte
{
    InstructionFetch,
    DataRead,
    DataWrite,
    DmaRead,
    DmaWrite,
    Refresh,
    SdramModeSet,
    SelfRefreshEnter,
    SelfRefreshExit,
    DmaSingleRead,
    DmaSingleWrite
}
