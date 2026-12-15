namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;
internal enum SmpcIntbackPhase : byte
{
    Idle, StatusPending, WaitingForContinue, WaitingForVBlankOut, PeripheralTransfer
}
