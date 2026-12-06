namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Compilation;

internal static partial class M68000
{
    internal static partial class X64
    {
        internal sealed class CompilationContext : global::RetroMediaLab.Chips.Common.Dynarec.X64.Emitter
        {
            internal bool CacheExecutionState { get; init; }
            internal bool CachePrefetch { get; init; }
            internal bool CacheGuestRegisters { get; init; }
            internal bool ObserveInstructionFetches { get; init; }
            internal long ReadOnlyDataBase { get; init; }
        }
    }
}
