namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4Cycles
{
    internal const int DefaultCpuCycleRatio = 8;
    internal const int ExceptionClocks = 5;
    private const int UnitShift = 2;
    private const uint InitialMemoryAccesses = 3;
    private const int MappedMemoryPenalty = 5, DirectMemoryPenalty = 2;
}
