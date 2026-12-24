namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;

internal sealed partial class AicaTimer
{
    private const uint TimerRegisterStride = sizeof(uint);
    private const uint TimerCounterMask = byte.MaxValue;
    private const int TimerModeShift = 8;
    private const uint TimerModeMask = 7;
    private const uint MaximumSamplesPerTick = 1u << (int)TimerModeMask;
    private const int FirstTimerInterruptBit = 6;
}
