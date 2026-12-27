namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public void AdvanceTimer(int elapsedCycles)
    {
        unchecked
        {
            if (Timer != 0)
            {
                Timer -= elapsedCycles;
                if (Timer <= 0)
                {
                    Timer += (_registers[TimerRegister].Low + 1) * TimerCyclesPerTick;
                    if ((_registers[InterruptMaskRegister].Low & TimerInterruptMask) != 0)
                    {
                        PendingInterrupts |= TimerInterruptMask;
                        UpdateSubIrq((uint)(PendingInterrupts & _registers[InterruptMaskRegister].Low) >> InterruptPriorityShift);
                    }
                }
            }
        }
    }
}
