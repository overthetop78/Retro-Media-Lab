namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed class SharedCodeCache<TKey> : IDisposable where TKey : notnull
    {
        private readonly object _gate = new();
        private readonly Dictionary<TKey, CacheEntry> _entries = [];
        private readonly Dictionary<TKey, TaskCompletionSource<Exception?>> _inFlight = [];
        private readonly Func<TKey, MachineImage> _compile;
        private readonly LinkedList<CacheEntry> _idle = new();
        private readonly int _maximumIdleEntries;
        private readonly long _maximumIdleBytes;
        private long _idleBytes;
#if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticCompilationAttempts, _diagnosticSuccessfulCompilations, _diagnosticRecompilations, _diagnosticPublicationFailures;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<TKey, int> _diagnosticBuilds = new();
#endif
        private bool _disposed;

        internal SharedCodeCache(Func<TKey, MachineImage> compile,
            int maximumIdleEntries = 0, long maximumIdleBytes = 0)
        {
            ArgumentNullException.ThrowIfNull(compile);
            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleEntries);
            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleBytes);
            _compile = compile;
            _maximumIdleEntries = maximumIdleEntries;
            _maximumIdleBytes = maximumIdleBytes;
        }

        internal sealed class CacheEntry(TKey key, CodeOwner code, int codeBytes)
        {
            internal readonly TKey Key = key;
            internal readonly CodeOwner Code = code;
            internal readonly int CodeBytes = codeBytes;
            internal LinkedListNode<CacheEntry>? IdleNode;
            internal int Users;
        }

        internal bool TryAcquire(TKey key, out Lease? lease)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_entries.TryGetValue(key, out CacheEntry? entry))
                {
                    lease = AddUser(entry);
                    RemoveIdle(entry);
                    return true;
                }
                lease = null;
                return false;
            }
        }

        internal Lease Acquire(TKey key)
        {
            while (true)
            {
                TaskCompletionSource<Exception?> flight;
                bool owner;
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_entries.TryGetValue(key, out CacheEntry? entry))
                    {
                        Lease lease = AddUser(entry);
                        RemoveIdle(entry);
                        return lease;
                    }

                    if (_inFlight.TryGetValue(key, out var existing))
                    {
                        flight = existing;
                        owner = false;
                    }
                    else
                    {
                        flight = new(TaskCreationOptions.RunContinuationsAsynchronously);
                        _inFlight.Add(key, flight);
                        owner = true;
                    }
                }

                if (!owner)
                {
                    Exception? failure = flight.Task.GetAwaiter().GetResult();
                    if (failure is not null)
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
                    // The published entry may have been evicted before we woke up.
                    // Acquire a normal lease under the cache lock, or become the next owner.
                    continue;
                }

                Exception? error = null;
                try
                {
                    return CompileAndPublish(key);
                }
                catch (Exception exception)
                {
                    error = exception;
                    throw;
                }
                finally
                {
                    lock (_gate)
                    {
                        _inFlight.Remove(key);
                        flight.TrySetResult(error);
                    }
                }
            }
        }

        private Lease CompileAndPublish(TKey key)
        {

#if RML_DYNAREC_DIAGNOSTICS
            Interlocked.Increment(ref _diagnosticCompilationAttempts);
#endif
            MachineImage image = _compile(key);
#if RML_DYNAREC_DIAGNOSTICS
            Interlocked.Increment(ref _diagnosticSuccessfulCompilations);
            if (_diagnosticBuilds.AddOrUpdate(key, 1, static (_, previous) => previous + 1) > 1)
                Interlocked.Increment(ref _diagnosticRecompilations);
            CodeOwner? candidate;
            try { candidate = CodeOwner.Publish(image); }
            catch
            {
                Interlocked.Increment(ref _diagnosticPublicationFailures);
                throw;
            }
#else
            CodeOwner? candidate = CodeOwner.Publish(image);
#endif
            Lease? failedLease = null;
            try
            {
                var entry = new CacheEntry(key, candidate, image.Bytes.Length);
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    // Defensive check; normal Acquire serializes compilation per key.
                    if (_entries.TryGetValue(key, out CacheEntry? winner))
                    {
                        Lease winnerLease = AddUser(winner);
                        RemoveIdle(winner);
                        return winnerLease;
                    }

                    Lease lease = AddUser(entry);
                    try
                    {
                        _entries.Add(key, entry);
                        candidate = null;
                        return lease;
                    }
                    catch
                    {
                        failedLease = lease;
                        throw;
                    }
                }
            }
            finally
            {
                failedLease?.Dispose();
                candidate?.Dispose();
            }
        }

        private Lease AddUser(CacheEntry entry)
        {
            entry.Users = checked(entry.Users + 1);
            try
            {
                return new Lease(this, entry);
            }
            catch
            {
                entry.Users--;
                throw;
            }
        }

        private void RemoveIdle(CacheEntry entry)
        {
            if (entry.IdleNode is not { } node)
                return;
            _idle.Remove(node);
            entry.IdleNode = null;
            _idleBytes -= entry.CodeBytes;
        }

        private void Release(CacheEntry entry)
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                if (entry.Users <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                if (--entry.Users != 0)
                    return;

                if (!_entries.TryGetValue(entry.Key, out CacheEntry? installed) ||
                    !ReferenceEquals(installed, entry))
                {
                    (releases ??= []).Add(entry.Code);
                }
                else if (_disposed || _maximumIdleEntries == 0 ||
                    entry.CodeBytes > _maximumIdleBytes)
                {
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
                else
                {
                    entry.IdleNode = _idle.AddLast(entry);
                    _idleBytes += entry.CodeBytes;
                    while (_idle.Count > _maximumIdleEntries || _idleBytes > _maximumIdleBytes)
                    {
                        CacheEntry oldest = _idle.First!.Value;
                        RemoveIdle(oldest);
                        _entries.Remove(oldest.Key);
                        (releases ??= []).Add(oldest.Code);
                    }
                }
            }
            ReleaseAll(releases);
        }

        internal void TrimIdle()
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                while (_idle.First is { } node)
                {
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
            }
            ReleaseAll(releases);
        }

        internal void TrimIdleForCapacity(int requestedBytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedBytes);
            while (!CodePool.HasCapacity(requestedBytes))
            {
                CodeOwner release;
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_idle.First is not { } node)
                        return;
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    release = entry.Code;
                }

                // Releasing can unregister unwind metadata and take the pool lock.
                // Never perform this operation with the dictionary lock held.
                release.Dispose();
            }
        }

        public void Dispose()
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
                while (_idle.First is { } node)
                {
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
                // A live lease remains valid and releases its code normally.
            }
            ReleaseAll(releases);
        }

        private static void ReleaseAll(List<CodeOwner>? releases)
        {
            if (releases is null)
                return;
            foreach (CodeOwner code in releases)
                code.Dispose();
        }

        internal sealed class Lease : IDisposable
        {
            private readonly SharedCodeCache<TKey> _cache;
            private CacheEntry? _entry;

            internal Lease(SharedCodeCache<TKey> cache, CacheEntry entry)
            {
                _cache = cache;
                _entry = entry;
            }

            internal TKey Key => (Volatile.Read(ref _entry)
                ?? throw new ObjectDisposedException(nameof(Lease))).Key;

            internal nint Address
            {
                get
                {
                    CacheEntry entry = Volatile.Read(ref _entry)
                        ?? throw new ObjectDisposedException(nameof(Lease));
                    return entry.Code.Entry;
                }
            }

            private void Release()
            {
                CacheEntry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null)
                    _cache.Release(entry);
            }

            public void Dispose()
            {
                Release();
                GC.SuppressFinalize(this);
            }

            ~Lease() => Release();
        }
    }
}
