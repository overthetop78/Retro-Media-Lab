namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed class SharedCodeCache<TKey> where TKey : notnull
    {
        private readonly object _gate = new();
        private readonly Dictionary<TKey, CacheEntry> _entries = [];
        private readonly Func<TKey, MachineImage> _compile;

        internal SharedCodeCache(Func<TKey, MachineImage> compile)
        {
            ArgumentNullException.ThrowIfNull(compile);
            _compile = compile;
        }

        internal sealed class CacheEntry(TKey key, CodeOwner code)
        {
            internal readonly TKey Key = key;
            internal readonly CodeOwner Code = code;
            internal int Users;
        }

        internal bool TryAcquire(TKey key, out Lease? lease)
        {
            lock (_gate)
            {
                if (_entries.TryGetValue(key, out CacheEntry? entry))
                {
                    lease = AddUser(entry);
                    return true;
                }
                lease = null;
                return false;
            }
        }

        internal Lease Acquire(TKey key)
        {
            if (TryAcquire(key, out Lease? existing))
                return existing!;

            CodeOwner? candidate = CodeOwner.Publish(_compile(key));
            Lease? failedLease = null;
            try
            {
                var entry = new CacheEntry(key, candidate);
                lock (_gate)
                {
                    // Another worker may have finished the same immutable identity.
                    if (_entries.TryGetValue(key, out CacheEntry? winner))
                        return AddUser(winner);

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

        private void Release(CacheEntry entry)
        {
            bool last;
            lock (_gate)
            {
                if (entry.Users <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                entry.Users--;
                last = entry.Users == 0;
                if (last && _entries.TryGetValue(entry.Key, out CacheEntry? installed) &&
                    ReferenceEquals(installed, entry))
                {
                    _entries.Remove(entry.Key);
                }
            }
            if (last)
                entry.Code.Dispose();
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
