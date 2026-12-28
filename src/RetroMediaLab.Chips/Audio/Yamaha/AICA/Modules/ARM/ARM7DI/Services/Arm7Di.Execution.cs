using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private void RunInterpreter(uint cycleCount)
    {
        if (!Enabled)
            return;

        Span<Arm7RegisterPair> registers = Reg;
        Arm7ClockTicks = unchecked(Arm7ClockTicks - (int)cycleCount);
        while (Arm7ClockTicks < 0)
        {
            if (registers[(int)INTR_PEND].I != 0)
                CPUFiq();

            registers[(int)RN_PC].I = unchecked(registers[(int)R15_ARM_NEXT].I + CompilationConstants.PcOperandAdvance);
            ExecuteInstruction(registers, ref Arm7ClockTicks);
        }
    }

    private void RestoreCycleCarry()
    {
        // A saved native budget has the opposite sign to the interpreter's carry.
        Arm7ClockTicks = unchecked(Arm7ClockTicks - (int)NativeCycleBudget);
        NativeCycleBudget = 0;
    }

    internal void AvoidRaceCondition()
    {
        if (_nativeSampleActive)
            NativeCycleBudget = unchecked((uint)Math.Max(unchecked((int)NativeCycleBudget), InterruptSynchronizationCycles));
        else
        {
            RestoreCycleCarry();
            Arm7ClockTicks = Math.Min(Arm7ClockTicks, -InterruptSynchronizationCycles);
        }
    }
}
