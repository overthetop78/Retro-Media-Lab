namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

internal enum Sh7095BscPhase : byte
{
    Idle,
    AwaitingBus,
    Precharge,
    Activating,
    Transferring,
    Discarding,
    Refreshing,
    Completing,
    CommandPrecharge
}

internal enum Sh7095BscMemory : byte
{
    Ordinary,
    BurstRom,
    Sdram,
    Dram,
    PseudoSram
}
