namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int TimerCyclesPerTick = 384 * 4;
    private const int StopwatchCounterMask = 0xfff;
}
