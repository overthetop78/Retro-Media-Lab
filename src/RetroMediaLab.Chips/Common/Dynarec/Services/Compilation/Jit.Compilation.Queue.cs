using System.Collections.Concurrent;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class CompilationQueue : IDisposable
    {
        internal void ValidateOwnershipTransfer()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_pumping) throw new InvalidOperationException(IrErrors.Compilation);
        }
        internal void TransferOwner(int thread) => _ownerThread = thread;

        internal bool MeasureAcquisition { get; set; }
        internal ulong ProfilingEpoch { get; set; }

        private int _ownerThread;
        private readonly int _maximumPending;
        private readonly Native.SharedCodeCache<CodeIdentity> _cache;
        private readonly SemaphoreSlim _slots;
        private readonly CancellationTokenSource _stop;
        private readonly Dictionary<Key, CompilationWork> _pending = [];
        private readonly ConcurrentQueue<CompilationWork> _ready = new();
        private bool _disposed;
        private bool _pumping;

        internal CompilationQueue(int ownerThread, int maximumPending,
            Native.SharedCodeCache<CodeIdentity> cache, SemaphoreSlim slots)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPending);
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentNullException.ThrowIfNull(slots);
            if (ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Compilation);
            _ownerThread = ownerThread;
            _maximumPending = maximumPending;
            _cache = cache;
            _slots = slots;
            _stop = new CancellationTokenSource();
        }

        // Called only by the owning execution engine, between native chains.
        internal bool HasReady => _pending.Count != 0 && !_ready.IsEmpty;

        internal bool CanAccept
        {
            get
            {
                EnsureOwner();
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _pending.Count < _maximumPending;
            }
        }

        internal bool IsPending(Key key)
        {
            EnsureOwner();
            return _pending.ContainsKey(key);
        }

        // True transfers the ticket to the queue. False or an exception does not.
        internal bool Request(CodeIdentity identity, DependencyIndex.Ticket ticket, ulong generation)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(identity);
            ArgumentNullException.ThrowIfNull(ticket);
            if (_pending.Count >= _maximumPending || _pending.ContainsKey(identity.Key))
                return false;
            var work = new CompilationWork(identity, ticket, generation)
            {
                MeasureAcquisition = MeasureAcquisition,
                ProfilingEpoch = ProfilingEpoch
            };
            _pending.Add(identity.Key, work);
            bool suppress = !ExecutionContext.IsFlowSuppressed();
            AsyncFlowControl flow = default;
            bool suppressed = false;
            try
            {
                if (suppress)
                {
                    flow = ExecutionContext.SuppressFlow();
                    suppressed = true;
                }
                work.Completion = Task.Run(async () =>
                {
                    try { await CompileAsync(work).ConfigureAwait(false); }
                    finally { _ready.Enqueue(work); }
                });
                return true;
            }
            catch
            {
                _pending.Remove(identity.Key);
                throw;
            }
            finally
            {
                if (suppressed) flow.Undo();
            }
        }

        private async Task CompileAsync(CompilationWork work)
        {
            bool entered = false;
            try
            {
                await _slots.WaitAsync(_stop.Token).ConfigureAwait(false);
                entered = true;
                _stop.Token.ThrowIfCancellationRequested();
                long acquisitionStart = work.MeasureAcquisition ? Stopwatch.GetTimestamp() : 0;
                try
                {
                    work.Code = _cache.Acquire(work.Identity);
                }
                finally
                {
                    if (work.MeasureAcquisition)
                        work.AcquisitionTicks = Stopwatch.GetTimestamp() - acquisitionStart;
                }
                if (_stop.IsCancellationRequested)
                    work.Cancelled = true;
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                work.Cancelled = true;
            }
            catch (Exception exception)
            {
                work.Error = exception;
            }
            finally
            {
                try
                {
                    if (work.Cancelled || work.Error is not null)
                        work.DiscardCode();
                }
                finally
                {
                    if (entered) _slots.Release();
                }
            }
        }

        private void EnsureOwner()
        {
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Compilation);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class CompilationQueue
    {
        internal void Pump(Action<CompilationWork> install)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(install);
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            if (_pending.Count == 0 || _ready.IsEmpty)
                return;
            _pumping = true;
            try
            {
                while (_ready.TryPeek(out CompilationWork? next))
                {
                    if (!next.Completion.IsCompleted)
                        break;
                    if (!_ready.TryDequeue(out CompilationWork? work))
                        break;

                    _pending.Remove(work.Identity.Key);
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        install(work);
                    }
                    finally
                    {
                        work.Dispose();
                    }
                }
            }
            finally
            {
                _pumping = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            _disposed = true;
            List<Exception>? errors = null;
            try
            {
                try
                {
                    _stop.Cancel();
                }
                catch (Exception exception)
                {
                    Remember(ref errors, exception);
                }
                foreach (CompilationWork work in _pending.Values)
                {
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        // Native resource unavailability is handled as a retryable
                        // compilation outcome by Pump; closing must use the same rule.
                        if (work.Error is not null &&
                            !Native.TryClassifyUnavailable(work.Error, out _))
                            Remember(ref errors, work.Error);
                    }
                    catch (Exception exception)
                    {
                        Remember(ref errors, exception);
                    }
                    finally
                    {
                        try
                        {
                            work.Dispose();
                        }
                        catch (Exception exception)
                        {
                            Remember(ref errors, exception);
                        }
                    }
                }
            }
            finally
            {
                _pending.Clear();
                _ready.Clear();
                _stop.Dispose();
            }
            if (errors is not null)
                throw new AggregateException(IrErrors.Compilation, errors);
        }

        private static void Remember(ref List<Exception>? errors, Exception exception)
        {
            errors ??= [];
            errors.Add(exception);
        }
    }
}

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
