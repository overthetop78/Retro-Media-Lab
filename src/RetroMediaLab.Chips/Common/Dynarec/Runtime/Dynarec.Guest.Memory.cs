using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMemorySpace
    {
        internal ulong Id;
        internal nint Root;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePage
    {
        internal nint Backing;
        internal PageAccess Permissions;
        internal ulong MappingVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeBacking
    {
        internal nint Host;
        internal int Length;
        internal BackingFlags Flags;
        internal ulong ContentVersion;
    }

    internal sealed class GuestMemory : IDisposable
    {
        private sealed class Backing : IDisposable
        {
            private readonly ReadOnlyMemory<byte> _memory;
            private MemoryHandle _pin;
            internal NativeBacking* Native;
            internal int References;
            internal Backing(ReadOnlyMemory<byte> memory, MemoryHandle pin, ulong version)
            {
                _memory = memory;
                Native = (NativeBacking*)NativeMemory.AllocZeroed((nuint)sizeof(NativeBacking));
                if (Native == null) throw new OutOfMemoryException();
                Native->Host = (nint)pin.Pointer;
                Native->Length = memory.Length;
                Native->ContentVersion = version;
                _pin = pin;
            }
            public void Dispose()
            {
                if (Native == null) return;
                NativeBacking* native = Native;
                Native = null;
                try { _pin.Dispose(); }
                finally
                {
                    NativeMemory.Free(native);
                    GC.KeepAlive(_memory);
                }
            }
        }

        private sealed class Page
        {
            internal readonly int Space;
            internal readonly ulong Address;
            internal readonly Backing Owner;
            internal NativePage* Native;
            internal Page(int space, ulong address, Backing owner, NativePage* native)
            {
                Space = space;
                Address = address;
                Owner = owner;
                Native = native;
            }
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemoryLayout _layout;
        internal GuestMemoryLayout Layout => _layout;
        private readonly NativeAddressTable?[] _tables;
        private readonly Dictionary<(int Space, ulong Address), Page> _pages = [];
        private readonly Dictionary<(nint Host, int Length), Backing> _backings = [];
        private readonly List<Page> _retired = [];
        private readonly List<WeakReference<ICodeInvalidationTarget>> _observers = [];
        private readonly List<WeakReference<ExecutionLease>> _executions = [];
        private int _activeExecutions;
        private NativeMemorySpace* _native;
        private NativePage* _missing;
        private ulong _version;
        private bool _disposed;
        internal nint Address { get { EnsureOwner(); return (nint)_native; } }
        internal ulong Generation => _version;

        internal GuestMemory(ExecutionStorage execution, ReadOnlySpan<MemorySpaceSpec> specs)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            _execution = execution;
            _ = _pages.Values; _ = _backings.Values;
            _layout = new GuestMemoryLayout(specs);
            _tables = new NativeAddressTable?[specs.Length];
            try
            {
                if (specs.IsEmpty) throw Errors.Create(ErrorCode.Layout);
                _native = (NativeMemorySpace*)NativeMemory.AllocZeroed(
                    checked((nuint)specs.Length * (nuint)sizeof(NativeMemorySpace)));
                _missing = (NativePage*)NativeMemory.AllocZeroed((nuint)sizeof(NativePage));
                if (_native == null || _missing == null) throw new OutOfMemoryException();
                for (int i = 0; i < specs.Length; i++)
                {
                    specs[i].Validate();
                    var table = new NativeAddressTable(execution,
                        new(specs[i].AddressBits, specs[i].PageShift), (nint)_missing);
                    _tables[i] = table;
                    _native[i] = new() { Id = specs[i].Id, Root = table.Address };
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal ExecutionLease RegisterExecution(ExecutionStorage execution)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(execution);
            if (execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            var lease = new ExecutionLease(this, execution);
            _executions.Add(lease.Weak);
            return lease;
        }

        internal sealed class ExecutionLease : IDisposable
        {
            private GuestMemory? _owner;
            private readonly ExecutionStorage _execution;
            private bool _active;
            internal WeakReference<ExecutionLease> Weak { get; }
            internal ExecutionLease(GuestMemory owner, ExecutionStorage execution)
            { _owner = owner; _execution = execution; Weak = new(this); }
            internal void Enter()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (_active) throw Errors.Create(ErrorCode.Session);
                owner._activeExecutions = checked(owner._activeExecutions + 1);
                _active = true;
            }
            internal void Leave()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (!_active) throw Errors.Create(ErrorCode.Session);
                _active = false; owner._activeExecutions--;
            }
            internal void Signal()
            {
                if (_active && _execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            }
            public void Dispose()
            {
                GuestMemory? owner = _owner;
                if (owner is null) return;
                if (owner._thread != Environment.CurrentManagedThreadId || _active)
                    throw Errors.Create(ErrorCode.Session);
                owner._executions.Remove(Weak); _owner = null;
            }
        }

        internal IDisposable Subscribe(ICodeInvalidationTarget target)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(target);
            var weak = new WeakReference<ICodeInvalidationTarget>(target);
            var subscription = new ChangeSubscription(this, weak);
            _observers.Add(weak);
            return subscription;
        }

        private void NotifyChanged(ulong space, ulong address, ulong bytes)
        {
            Exception? first = null;
            for (int i = 0; i < _observers.Count; i++)
            {
                if (!_observers[i].TryGetTarget(out ICodeInvalidationTarget? target))
                {
                    _observers.RemoveAt(i--);
                    continue;
                }
                try { target.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private sealed class ChangeSubscription(GuestMemory owner,
            WeakReference<ICodeInvalidationTarget> target) : IDisposable
        {
            private GuestMemory? _owner = owner;
            public void Dispose()
            {
                GuestMemory? current = _owner;
                if (current is null) return;
                if (current._thread != Environment.CurrentManagedThreadId)
                    throw Errors.Create(ErrorCode.Session);
                current._observers.Remove(target);
                _owner = null;
            }
        }

        internal int SpaceIndex(ulong id)
        {
            EnsureOwner();
            return _layout.SpaceIndex(id);
        }
        internal MemorySpaceSpec Space(int index)
        {
            EnsureOwner();
            if ((uint)index >= (uint)_layout.Count) throw Errors.Create(ErrorCode.Layout);
            return _layout.Space(index);
        }
        internal void MapRam(ulong space, ulong address, Memory<byte> memory)
            => Map(space, address, memory, PageAccess.Read | PageAccess.Write);
        internal void MapRom(ulong space, ulong address, ReadOnlyMemory<byte> memory)
            => Map(space, address, memory, PageAccess.Read);

        private void Map(ulong space, ulong address, ReadOnlyMemory<byte> memory, PageAccess access)
        {
            int index = SpaceIndex(space);
            MemorySpaceSpec spec = _layout.Space(index);
            if ((address & spec.PageMask) != 0 || memory.IsEmpty || memory.Length > spec.PageBytes)
                throw Errors.Create(ErrorCode.Layout);
            nint slot = _tables[index]!.SlotAddress(address);
            _pages.EnsureCapacity(checked(_pages.Count + 1));
            _backings.EnsureCapacity(checked(_backings.Count + 1));
            _retired.EnsureCapacity(checked(_retired.Count + 1));
            MemoryHandle pin = memory.Pin();
            bool adopted = false;
            Backing? backing = null;
            NativePage* native = null;
            try
            {
                if (pin.Pointer == null) throw Errors.Create(ErrorCode.State);
                var physical = ((nint)pin.Pointer, memory.Length);
                if (!_backings.TryGetValue(physical, out backing))
                {
                    backing = new Backing(memory, pin, NextVersion());
                    adopted = true;
                    foreach (Backing existing in _backings.Values)
                        if ((existing.Native->Flags & BackingFlags.ObservedCode) != 0 &&
                            Overlap(existing.Native->Host, existing.Native->Length,
                                backing.Native->Host, backing.Native->Length))
                            backing.Native->Flags |= BackingFlags.ObservedCode;
                    try { _backings.Add(physical, backing); }
                    catch { backing.Dispose(); backing = null; throw; }
                }
                native = (NativePage*)NativeMemory.AllocZeroed((nuint)sizeof(NativePage));
                if (native == null) throw new OutOfMemoryException();
                *native = new() { Backing = (nint)backing.Native, Permissions = access,
                    MappingVersion = NextVersion() };
                var page = new Page(index, address, backing, native);
                _pages.TryGetValue((index, address), out Page? old);
                int references = checked(backing.References + 1);
                _pages[(index, address)] = page;
                backing.References = references;
                System.Threading.Volatile.Write(ref *(nint*)slot, (nint)native);
                native = null;
                Signal();
                if (old is not null) Retire(old);
                NotifyChanged(space, address, (ulong)spec.PageBytes);
            }
            finally
            {
                if (native != null) NativeMemory.Free(native);
                if (!adopted) pin.Dispose();
                if (backing is not null && backing.References == 0)
                {
                    _backings.Remove((backing.Native->Host, backing.Native->Length));
                    backing.Dispose();
                }
            }
        }

        internal void Unmap(ulong space, ulong address)
        {
            int index = SpaceIndex(space);
            MemorySpaceSpec spec = _layout.Space(index);
            if ((address & spec.PageMask) != 0) throw Errors.Create(ErrorCode.Layout);
            if (!_pages.TryGetValue((index, address), out Page? page)) return;
            _retired.EnsureCapacity(checked(_retired.Count + 1));
            _tables[index]!.Revoke(address);
            _pages.Remove((index, address));
            NextVersion();
            Signal();
            Retire(page);
            NotifyChanged(space, address, (ulong)spec.PageBytes);
        }

        internal bool TryReadCode(ulong space, ulong address, out byte value, out CodeDependency dependency)
        {
            EnsureOwner();
            value = 0;
            dependency = default;
            // Another core can be paused in an owner-thread helper here.
            // Reading code does not retire or replace a mapping.
            if (!TryPage(space, address, out Page? page, out int offset) ||
                (page.Native->Permissions & PageAccess.Device) != 0) return false;
            foreach (Backing backing in _backings.Values)
                if (Overlap(page.Owner.Native->Host, page.Owner.Native->Length,
                    backing.Native->Host, backing.Native->Length))
                    backing.Native->Flags |= BackingFlags.ObservedCode;
            NativeBacking* native = page.Owner.Native;
            value = ((byte*)native->Host)[offset];
            dependency = new(space, address, 1, page.Native->MappingVersion, native->ContentVersion);
            return true;
        }

        internal bool IsCurrent(CodeDependency dependency)
        {
            EnsureOwner();
            if (!TryPage(dependency.Space, dependency.Address, out Page? page, out int offset)) return false;
            return dependency.Length != 0 && dependency.Length <= (ulong)(page.Owner.Native->Length - offset) &&
                dependency.Generation == page.Native->MappingVersion &&
                dependency.ContentGeneration == page.Owner.Native->ContentVersion;
        }

        // Called after a write to an observed backing, including writes by DMA.
        internal void NotifyWrite(ulong space, ulong address, int bytes)
        {
            EnsureOwner();
            if (bytes < 0 || (bytes != 0 && address > ulong.MaxValue - (ulong)(bytes - 1)))
                throw Errors.Create(ErrorCode.Code);
            while (bytes != 0)
            {
                if (!TryPage(space, address, out Page? page, out int offset))
                    throw Errors.Create(ErrorCode.State);
                int count = Math.Min(bytes, page.Owner.Native->Length - offset);
                nint start = (nint)((byte*)page.Owner.Native->Host + offset);
                foreach (Backing backing in _backings.Values)
                    if ((backing.Native->Flags & BackingFlags.ObservedCode) != 0 &&
                        Overlap(start, count, backing.Native->Host, backing.Native->Length))
                    {
                        backing.Native->ContentVersion = NextVersion();
                        foreach (Page alias in _pages.Values)
                            if (ReferenceEquals(alias.Owner, backing))
                            {
                                nuint begin = (nuint)start > (nuint)backing.Native->Host
                                    ? (nuint)start : (nuint)backing.Native->Host;
                                nuint writeEnd = checked((nuint)start + (nuint)count);
                                nuint backingEnd = checked((nuint)backing.Native->Host + (nuint)backing.Native->Length);
                                nuint end = writeEnd < backingEnd ? writeEnd : backingEnd;
                                ulong backingOffset = (ulong)(begin - (nuint)backing.Native->Host);
                                NotifyChanged(_layout.Space(alias.Space).Id,
                                    checked(alias.Address + backingOffset), (ulong)(end - begin));
                            }
                    }
                bytes -= count;
                if (bytes != 0) address += (ulong)count;
            }
        }

        internal void CollectRetired()
        {
            EnsureOwner();
            if (_execution.IsExecuting || _activeExecutions != 0) return;
            Exception? first = null;
            foreach (Page page in _retired)
                try { Release(page); } catch (Exception error) { first ??= error; }
            _retired.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }

        private bool TryPage(ulong space, ulong address,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Page? page, out int offset)
        {
            page = null;
            offset = 0;
            if (!_layout.TrySpaceIndex(space, out int index)) return false;
            MemorySpaceSpec spec = _layout.Space(index);
            if (spec.AddressBits < Limits.AddressBits && (address >> spec.AddressBits) != 0) return false;
            offset = (int)(address & spec.PageMask);
            return _pages.TryGetValue((index, address & ~spec.PageMask), out page) &&
                offset < page.Owner.Native->Length && (page.Native->Permissions & PageAccess.Read) != 0;
        }
        private void Retire(Page page)
        {
            if (_execution.IsExecuting || _activeExecutions != 0) _retired.Add(page);
            else Release(page);
        }
        private void Release(Page page)
        {
            NativePage* native = page.Native;
            page.Native = null;
            NativeMemory.Free(native);
            Backing backing = page.Owner;
            if (--backing.References == 0)
            {
                _backings.Remove((backing.Native->Host, backing.Native->Length));
                backing.Dispose();
            }
        }
        private void Signal()
        {
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            for (int i = 0; i < _executions.Count; i++)
                if (_executions[i].TryGetTarget(out ExecutionLease? lease)) lease.Signal();
                else _executions.RemoveAt(i--);
        }
        private ulong NextVersion() => _version = checked(_version + 1);
        private static bool Overlap(nint a, int aBytes, nint b, int bBytes)
            => (nuint)a < checked((nuint)b + (nuint)bBytes) &&
                (nuint)b < checked((nuint)a + (nuint)aBytes);
        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread) throw Errors.Create(ErrorCode.Session);
        }

        ~GuestMemory() { try { ReleaseResources(false); } catch { } }
        public void Dispose()
        {
            ReleaseResources(true);
            GC.SuppressFinalize(this);
        }
        private void ReleaseResources(bool checkThread)
        {
            if (_disposed) return;
            if (checkThread)
            {
                EnsureOwner();
                if (_execution.IsExecuting || _activeExecutions != 0) throw Errors.Create(ErrorCode.Session);
            }
            Exception? first = null;
            try
            {
                if (_tables is not null)
                    foreach (NativeAddressTable? table in _tables)
                        try
                        {
                            if (checkThread) table?.Dispose();
                            else table?.ReleaseAllocations();
                        }
                        catch (Exception error) { first ??= error; }
                foreach (Page page in _pages.Values)
                    try { Release(page); } catch (Exception error) { first ??= error; }
                foreach (Page page in _retired)
                    try { Release(page); } catch (Exception error) { first ??= error; }
            }
            finally
            {
                _pages.Clear(); _retired.Clear(); _backings.Clear(); _observers.Clear(); _executions.Clear();
                NativeMemory.Free(_native); NativeMemory.Free(_missing);
                _native = null; _missing = null; _disposed = true;
            }
            if (first is not null) throw Errors.Wrap(first);
        }
    }
}
