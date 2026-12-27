using System;
using System.Collections.Generic;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class SharedCodeCache
    {
        internal sealed class Entry(CodeFingerprint fingerprint, PublishedImage code)
        {
            internal readonly CodeFingerprint Fingerprint = fingerprint;
            internal readonly PublishedImage Code = code;
            internal int References = 1;
        }
        private readonly object Gate = new();
        private readonly Dictionary<CodeFingerprint, Entry> Entries = [];

        internal CodeLease Acquire(CodeFingerprint fingerprint, Func<PublishedImage> factory)
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
                if (Entries.TryGetValue(fingerprint, out Entry? cached)) return Retain(cached);

            // Compilation, platform registration and losing-image disposal run outside Gate.
            PublishedImage? candidate = factory();
            CodeLease? result = null;
            try
            {
                lock (Gate)
                {
                    if (Entries.TryGetValue(fingerprint, out Entry? cached)) result = Retain(cached);
                    else
                    {
                        var entry = new Entry(fingerprint, candidate);
                        result = new CodeLease(this, entry);
                        Entries.Add(fingerprint, entry);
                        result.Commit();
                        candidate = null;
                    }
                }
                candidate?.Dispose(); candidate = null;
                return result;
            }
            catch (Exception error)
            {
                Exception failure = error;
                try { result?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                try { candidate?.Dispose(); }
                catch (Exception cleanup) { failure = new AggregateException(failure, cleanup); }
                throw Errors.Wrap(failure);
            }
        }
        private CodeLease Retain(Entry entry)
        {
            int references = checked(entry.References + 1);
            var lease = new CodeLease(this, entry);
            entry.References = references;
            lease.Commit();
            return lease;
        }

        private void Release(Entry entry)
        {
            lock (Gate)
            {
                if (!Entries.TryGetValue(entry.Fingerprint, out Entry? current) || !ReferenceEquals(current, entry))
                    throw Errors.Create(ErrorCode.Code);
                if (--entry.References != 0) return;
                Entries.Remove(entry.Fingerprint);
            }
            entry.Code.Dispose();
        }

        internal sealed class CodeLease : IDisposable
        {
            private Entry? _entry;
            private bool _committed;
            private readonly SharedCodeCache _cache;
            internal CodeLease(SharedCodeCache cache, Entry entry)
            {
                _cache = cache;
                _entry = entry;
            }
            internal void Commit() => _committed = true;
            internal PublishedImage Code => Volatile.Read(ref _entry)?.Code
                ?? throw new ObjectDisposedException(nameof(CodeLease));
            ~CodeLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose()
            {
                ReleaseOnce();
                GC.SuppressFinalize(this);
            }
            private void ReleaseOnce()
            {
                Entry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null && _committed) _cache.Release(entry);
            }
        }
    }
}
