using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct TranslationDomainKey(ulong Mode, ulong Variant,
        ulong MemoryView, uint Continuation)
    {
        internal static TranslationDomainKey From(TranslationLocation location)
            => new(location.Mode, location.Variant, location.MemoryView, location.Continuation);
    }

    internal sealed class BindingDomain : ICodeInvalidationTarget, IDisposable
    {
        private readonly record struct SourcePage(ulong Space, ulong Address);
        private sealed class Binding(SharedCodeCache.CodeLease code,
            CodeDependency[] dependencies, SourcePage[] pages, ulong pc, long sequence)
        {
            internal readonly SharedCodeCache.CodeLease Code = code;
            internal readonly List<ulong> Entries = [];
            internal readonly CodeDependency[] Dependencies = dependencies;
            internal readonly SourcePage[] Pages = pages;
            internal readonly long Sequence = sequence;
            internal readonly LinkedListNode<ulong> Retirement = new(pc);
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly GuestMemoryLayout _memory;
        private readonly Func<CodeDependency, bool> _validate;
        private readonly NativeAddressTable _table;
        private readonly Dictionary<ulong, Binding> _bindings = [];
        private readonly Dictionary<ulong, (Binding Owner, nint Address)> _entries = [];
        private readonly LinkedList<ulong> _retirementOrder = new();
        private static long _nextInstallSequence;
        internal long OldestSequence
        {
            get
            {
                EnsureOwner();
                return _retirementOrder.First is { } first
                    ? _bindings[first.Value].Sequence : long.MaxValue;
            }
        }
        private readonly Dictionary<SourcePage, HashSet<ulong>> _sources = [];
        private IDisposable? _subscription;
        private bool _disposed;
        internal TranslationDomainKey Key { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address { get { EnsureOwner(); return _table.Address; } }
        internal int SpillBytes { get; private set; }

        internal BindingDomain(ExecutionStorage execution, GuestMemory memory,
            Func<CodeDependency, bool> validate, DispatchGeometry geometry,
            TranslationDomainKey key, HostLayoutKey layout, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(validate);
            _memory = memory.Layout; _validate = validate; Key = key; Layout = layout;
            _table = new NativeAddressTable(execution, geometry, missingEntry);
            try { _subscription = memory.Subscribe(this); }
            catch { _table.Dispose(); throw; }
        }

        internal bool TryGet(ulong pc, out nint entry)
        {
            EnsureOwner();
            if (_entries.TryGetValue(pc, out var binding))
            {
                entry = binding.Address;
                return true;
            }
            entry = 0;
            return false;
        }

        // Ownership of code transfers only after installation succeeds.
        internal void Install(TranslationLocation location, SharedCodeCache.CodeLease code,
            ReadOnlySpan<CodeDependency> dependencies)
        {
            EnsureOwner();
            if (TranslationDomainKey.From(location) != Key || code.Code.Layout != Layout)
                throw Errors.Create(ErrorCode.Code);
            var pages = new HashSet<SourcePage>();
            foreach (CodeDependency dependency in dependencies)
            {
                dependency.Validate();
                if (!_validate(dependency)) throw Errors.Create(ErrorCode.Code);
                MemorySpaceSpec space = _memory.Space(_memory.SpaceIndex(dependency.Space));
                ulong first = dependency.Address & ~space.PageMask;
                ulong last = checked(dependency.Address + dependency.Length - 1) & ~space.PageMask;
                for (ulong page = first; ; page = checked(page + (ulong)space.PageBytes))
                {
                    pages.Add(new(dependency.Space, page));
                    if (page == last) break;
                }
            }
            var keys = new SourcePage[pages.Count];
            pages.CopyTo(keys);
            var binding = new Binding(code, dependencies.ToArray(), keys, location.Pc,
                System.Threading.Interlocked.Increment(ref _nextInstallSequence));
            _ = _table.SlotAddress(location.Pc);
            foreach (NativeEntry entry in code.Code.Entries)
            {
                if (TranslationDomainKey.From(entry.Location) != Key || entry.Location.Pc == location.Pc)
                    throw Errors.Create(ErrorCode.Code);
                _ = _table.SlotAddress(entry.Location.Pc);
            }
            _bindings.EnsureCapacity(checked(_bindings.Count + 1));
            _entries.EnsureCapacity(checked(_entries.Count + code.Code.Entries.Length + 1));
            _sources.EnsureCapacity(checked(_sources.Count + keys.Length));
            if (_entries.TryGetValue(location.Pc, out var previous)) Remove(previous.Owner.Retirement.Value);
            try
            {
                foreach (SourcePage page in keys)
                {
                    if (!_sources.TryGetValue(page, out HashSet<ulong>? set))
                    {
                        set = [];
                        _sources.Add(page, set);
                    }
                    set.Add(location.Pc);
                }
                _bindings.Add(location.Pc, binding);
                _retirementOrder.AddLast(binding.Retirement);
                PublishEntry(location.Pc, code.Code.Address);
                foreach (NativeEntry entry in code.Code.Entries)
                    if (!_entries.ContainsKey(entry.Location.Pc))
                        PublishEntry(entry.Location.Pc, checked(code.Code.Address + entry.Offset));
                SpillBytes = Math.Max(SpillBytes, code.Code.SpillBytes);

                void PublishEntry(ulong pc, nint address)
                {
                    binding.Entries.Add(pc);
                    _entries.Add(pc, (binding, address));
                    _table.Publish(pc, address);
                }
            }
            catch
            {
                _bindings.Remove(location.Pc);
                if (binding.Retirement.List is not null) _retirementOrder.Remove(binding.Retirement);
                RemoveIndex(location.Pc, keys);
                foreach (ulong pc in binding.Entries)
                {
                    if (_entries.TryGetValue(pc, out var entry) && ReferenceEquals(entry.Owner, binding))
                    {
                        _entries.Remove(pc);
                        _table.Revoke(pc);
                    }
                }
                throw;
            }
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            if (bytes == 0) return;
            if (address > ulong.MaxValue - (bytes - 1)) throw Errors.Create(ErrorCode.Code);
            MemorySpaceSpec spec = _memory.Space(_memory.SpaceIndex(space));
            ulong first = address & ~spec.PageMask;
            ulong last = (address + bytes - 1) & ~spec.PageMask;
            Exception? firstError = null;
            for (ulong page = first; ; page = checked(page + (ulong)spec.PageBytes))
            {
                var key = new SourcePage(space, page);
                while (_sources.TryGetValue(key, out HashSet<ulong>? set) && set.Count != 0)
                {
                    ulong pc = 0;
                    bool found = false, stale = false;
                    using (HashSet<ulong>.Enumerator iterator = set.GetEnumerator())
                    {
                        while (iterator.MoveNext())
                        {
                            pc = iterator.Current;
                            if (!_bindings.TryGetValue(pc, out Binding? binding))
                            { found = stale = true; break; }
                            foreach (CodeDependency dependency in binding.Dependencies)
                                if (dependency.Space == space && dependency.Address <= address + bytes - 1 &&
                                    address <= dependency.Address + dependency.Length - 1)
                                { found = true; break; }
                            if (found) break;
                        }
                    }
                    if (!found) break;
                    if (stale) { set.Remove(pc); continue; }
                    try { Remove(pc); }
                    catch (Exception error) { firstError ??= error; }
                }
                if (page == last) break;
            }
            if (firstError is not null) throw Errors.Wrap(firstError);
        }

        internal bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_retirementOrder.First is not { } first) return false;
            Remove(first.Value);
            return true;
        }

        private void Remove(ulong pc)
        {
            if (!_bindings.Remove(pc, out Binding? binding)) return;
            _retirementOrder.Remove(binding.Retirement);
            Exception? first = null;
            foreach (ulong address in binding.Entries)
            {
                _entries.Remove(address);
                try { _table.Revoke(address); }
                catch (Exception error) { first ??= error; }
            }
            try { RemoveIndex(pc, binding.Pages); }
            finally { binding.Code.Dispose(); }
            if (first is not null) throw Errors.Wrap(first);
        }
        private void RemoveIndex(ulong pc, ReadOnlySpan<SourcePage> pages)
        {
            foreach (SourcePage page in pages)
                if (_sources.TryGetValue(page, out HashSet<ulong>? set))
                {
                    set.Remove(pc);
                    if (set.Count == 0) _sources.Remove(page);
                }
        }
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            Exception? first = null;
            try { _subscription?.Dispose(); } catch (Exception error) { first = error; }
            _subscription = null;
            while (_bindings.Count != 0)
            {
                ulong pc;
                using (Dictionary<ulong, Binding>.KeyCollection.Enumerator iterator = _bindings.Keys.GetEnumerator())
                {
                    if (!iterator.MoveNext()) break;
                    pc = iterator.Current;
                }
                try { Remove(pc); } catch (Exception error) { first ??= error; }
            }
            try { _table.Dispose(); } catch (Exception error) { first ??= error; }
            _sources.Clear(); _disposed = true;
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}
