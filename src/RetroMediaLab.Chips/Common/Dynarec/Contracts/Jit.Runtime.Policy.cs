namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct RuntimePolicy(
        uint HotThreshold,
        uint RetryDispatches,
        int MaximumBindings,
        int MaximumPendingCompilations,
        int CodePageShift)
    {
        internal void Validate()
        {
            if (HotThreshold == 0 || RetryDispatches == 0 || MaximumBindings <= 0 ||
                MaximumPendingCompilations <= 0 || (uint)CodePageShift >= MemoryConstants.AddressBits)
                throw new ArgumentOutOfRangeException(nameof(RuntimePolicy));
        }
    }
}
