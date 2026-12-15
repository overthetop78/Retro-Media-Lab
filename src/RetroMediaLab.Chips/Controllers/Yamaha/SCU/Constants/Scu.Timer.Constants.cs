namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const uint TimerEnabledMask = 1;
    private const uint Timer1SelectedLineMask = 0x100;
    private const uint Timer0CompareMask = 0x3ff;
    private const uint Timer0CounterMask = 0x1ff;
    private const uint Timer1CountMask = 0x1ff;
    private const uint Timer1ZeroCount = 0x200;
    private const uint TimerClockDivider = 4;
}
