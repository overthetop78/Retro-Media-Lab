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

    internal void AvoidRaceCondition()
    {
        if (UseDynarec)
            Reg[(int)CYCL_CNT].I = unchecked((uint)Math.Max(unchecked((int)Reg[(int)CYCL_CNT].I), InterruptSynchronizationCycles));
        else
            Arm7ClockTicks = Math.Min(Arm7ClockTicks, -InterruptSynchronizationCycles);
    }
}
