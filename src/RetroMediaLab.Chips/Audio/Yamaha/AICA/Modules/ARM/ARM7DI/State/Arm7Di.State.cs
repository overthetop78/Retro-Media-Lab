namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private readonly ulong[] RegisterStorage =
        GC.AllocateArray<ulong>(CompilationConstants.StateWords / 2, pinned: true);

    internal bool ArmIrqEnable;
    internal bool ArmFiqEnable;
    internal int ArmMode;
    internal bool Enabled;
    internal int Arm7ClockTicks;
    private ref uint NativeCycleBudget => ref Reg[(int)Arm7Register.CYCL_CNT].I;
}
