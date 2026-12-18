namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class CompilationWork : IDisposable
    {
        internal bool MeasureAcquisition;
        internal ulong ProfilingEpoch;
        internal long AcquisitionTicks;

        internal CodeIdentity Identity { get; }
        internal DependencyIndex.Ticket Ticket { get; }
        internal ulong Generation { get; }
        internal Task Completion = Task.CompletedTask;
        internal Exception? Error;
        internal bool Cancelled;
        internal Native.SharedCodeCache<CodeIdentity>.Lease? Code;

        internal CompilationWork(CodeIdentity identity, DependencyIndex.Ticket ticket, ulong generation)
        {
            Identity = identity;
            Ticket = ticket;
            Generation = generation;
        }

        internal Native.SharedCodeCache<CodeIdentity>.Lease TakeCode()
            => Interlocked.Exchange(ref Code, null)
                ?? throw new InvalidOperationException(IrErrors.Compilation);

        internal void DiscardCode()
            => Interlocked.Exchange(ref Code, null)?.Dispose();

        // The ticket belongs to the dependency index's owner thread.
        public void Dispose()
        {
            try
            {
                DiscardCode();
            }
            finally
            {
                Ticket.Dispose();
            }
        }
    }
}
