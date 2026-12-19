namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal static class CompilationPolicy
    {
        internal const int ReservedLogicalProcessors = 6;
        internal const int LogicalProcessorsPerCompiler = 3;
        internal const int MaximumCompilers = 4;
        internal const int MinimumCompilers = 1;
        internal const int HeatCapacityMultiplier = 4;
        internal const int MaximumIdleCodeEntries = 16384;
        internal const long MaximumIdleCodeBytes = 64L * 1024 * 1024;
        internal static int ConcurrentCompilers => Math.Clamp(
            (Environment.ProcessorCount - ReservedLogicalProcessors) / LogicalProcessorsPerCompiler,
            MinimumCompilers, MaximumCompilers);
    }
}
