namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

internal enum Sh7095DmaPhase : byte
{
    Idle,
    AwaitingBus,
    Reading,
    Writing,
    Completing
}
