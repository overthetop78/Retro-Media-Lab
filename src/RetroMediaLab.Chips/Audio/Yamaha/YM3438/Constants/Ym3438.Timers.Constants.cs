namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const uint TimerLatchCycle = 2u;
    private const uint TimerTickCycle = 1u;
    private const int ForcedTimerClockTestBit = 2;
    private const int TimerACounterBits = 10;
    private const int TimerACounterMask = (1 << TimerACounterBits) - 1;
    private const int TimerBCounterBits = 8;
    private const int TimerBCounterMask = (1 << TimerBCounterBits) - 1;
    private const int TimerBPrescalerPeriod = 16;
    private const int TimerBPrescalerMask = TimerBPrescalerPeriod - 1;
}
