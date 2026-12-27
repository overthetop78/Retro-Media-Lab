namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public void RebaseStopwatch(uint cycles)
    {
        unchecked
        {
            int ticks = (int)((cycles - (uint)Stopwatch) / (uint)TimerCyclesPerTick);
            _registers[StopwatchRegister].Word = (ushort)((_registers[StopwatchRegister].Word + ticks) & StopwatchCounterMask);
            Stopwatch += (int)((uint)(ticks * TimerCyclesPerTick) - cycles);
        }
    }
}
