namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
internal enum SmpcIntbackPhase : byte
{
    Idle, StatusPending, WaitingForContinue, WaitingForVBlankOut, PeripheralTransfer
}
