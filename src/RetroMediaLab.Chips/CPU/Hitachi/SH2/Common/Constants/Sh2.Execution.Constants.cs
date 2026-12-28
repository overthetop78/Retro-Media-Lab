namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal static class Sh2ExecutionConstants
{
    internal const int TakenBranchExtraClocks = 2;
    internal const int PollClocks = 3 + TakenBranchExtraClocks;
    internal const int DelayedBranchExtraClocks = 1;
    internal const ushort BranchToSelf = 0xaffe;
    internal const ushort BranchToPrevious = 0xaffd;
    internal const ushort Nop = 0x0009;
    internal const int DelayedPollClocks = 4 + DelayedBranchExtraClocks;
    internal const int DtLoopClocks = 2 + TakenBranchExtraClocks;
    internal const int Yield = 1;
    internal const int Stop = 2;
}
