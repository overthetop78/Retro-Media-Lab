using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CodeArena
    {
        private readonly record struct FreeRange(int Offset, int Bytes);
        private static readonly object Gate = new();
        private static CodeArena? _shared;
        private readonly ExecutableMemory _memory;
        private readonly List<FreeRange> _free = [];
        private readonly List<CodeAllocation> _retired = [];
        private int _owners;
        private int _active;
        private int _liveAllocations;
        private bool _draining;

        private CodeArena(int bytes)
        {
            _free.EnsureCapacity(1);
            _memory = ExecutableMemory.Create(bytes);
            _free.Add(new(0, bytes));
        }

        internal static ArenaOwner Acquire(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            lock (Gate)
            {
                CodeArena arena = _shared ??= new CodeArena(bytes);
                if (arena._memory.Length != bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                try
                {
                    int owners = checked(arena._owners + 1);
                    var owner = new ArenaOwner(arena);
                    arena._owners = owners;
                    return owner;
                }
                catch
                {
                    arena.CloseIfUnused();
                    throw;
                }
            }
        }

        private CodeAllocation Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int reserved = HostAbi.Align(bytes, Limits.StackAlignment);
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange range = _free[i];
                if (range.Bytes < reserved) continue;
                int live = checked(_liveAllocations + 1);
                _retired.EnsureCapacity(live);
                _free.EnsureCapacity(checked(_free.Count + live));
                var allocation = new CodeAllocation(this, range.Offset, bytes, reserved);
                int owners = checked(_owners + 1);
                if (range.Bytes == reserved) _free.RemoveAt(i);
                else _free[i] = new(checked(range.Offset + reserved), range.Bytes - reserved);
                _owners = owners;
                _liveAllocations = live;
                return allocation;
            }
            throw Errors.Create(ErrorCode.Capacity);
        }

        private void ReleaseRange(CodeAllocation allocation)
        {
            allocation._retired = true;
            _retired.Add(allocation);
        }

        private static void DrainRetired()
        {
            CodeArena arena;
            int remaining;
            lock (Gate)
            {
                if (_shared is not { } current || current._active != 0 || current._draining || current._retired.Count == 0)
                    return;
                arena = current; arena._draining = true;
                remaining = arena._retired.Count;
            }
            Exception? first = null;
            try
            {
                while (true)
                {
                    CodeAllocation allocation;
                    lock (Gate)
                    {
                        if (arena._active != 0) break;
                        if (remaining == 0)
                        {
                            if (first is not null || arena._retired.Count == 0) break;
                            remaining = arena._retired.Count;
                        }
                        int index = --remaining;
                        allocation = arena._retired[index];
                        arena._retired.RemoveAt(index);
                    }
                    bool released;
                    Exception? error;
                    try { released = allocation.TryReleaseResources(out error); }
                    catch (Exception failure) { released = false; error = failure; }
                    lock (Gate)
                    {
                        if (released)
                        {
                            arena._free.Add(new(allocation.Offset, allocation.ReservedBytes));
                            allocation._arena = null;
                            arena._owners--; arena._liveAllocations--;
                            arena.Coalesce();
                        }
                        else
                        {
                            arena._retired.Add(allocation);
                            first ??= error ?? Errors.Create(ErrorCode.Code);
                        }
                    }
                }
            }
            finally
            {
                lock (Gate)
                {
                    arena._draining = false;
                    arena.CloseIfUnused();
                }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private void Coalesce()
        {
            _free.Sort(static (a, b) => a.Offset.CompareTo(b.Offset));
            int written = 0;
            for (int i = 0; i < _free.Count; i++)
            {
                FreeRange current = _free[i];
                if (written != 0)
                {
                    FreeRange previous = _free[written - 1];
                    if (previous.Offset + previous.Bytes == current.Offset)
                    {
                        _free[written - 1] = new(previous.Offset,
                            checked(previous.Bytes + current.Bytes));
                        continue;
                    }
                }
                _free[written++] = current;
            }
            if (written != _free.Count) _free.RemoveRange(written, _free.Count - written);
        }

        private void CloseIfUnused()
        {
            if (_owners != 0 || _active != 0) return;
            _memory.Dispose();
            _shared = null;
        }

        internal sealed class ArenaOwner : IDisposable
        {
            private CodeArena? _arena;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private bool _executing;
            internal ArenaOwner(CodeArena arena) => _arena = arena;

            internal CodeAllocation Allocate(int bytes)
            {
                EnsureOwner();
                DrainRetired();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    return _arena.Allocate(bytes);
                }
            }

            // Enter/Leave surround the entire native dispatch session.
            // No arena operation occurs at an instruction or linked-block boundary.
            internal void Enter()
            {
                EnsureOwner();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    _arena._active = checked(_arena._active + 1);
                    _executing = true;
                }
            }

            internal void Leave()
            {
                EnsureOwner();
                lock (Gate)
                {
                    if (!_executing || _arena is null)
                        throw Errors.Create(ErrorCode.Session);
                    CodeArena arena = _arena;
                    _executing = false;
                    arena._active--;
                    arena.CloseIfUnused();
                }
                DrainRetired();
            }

            ~ArenaOwner() { try { Release(false); } catch { } }
            public void Dispose()
            {
                Release(true);
                GC.SuppressFinalize(this);
            }
            private void Release(bool checkThread)
            {
                if (checkThread) EnsureOwner();
                lock (Gate)
                {
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    CodeArena? arena = _arena;
                    if (arena is null) return;
                    _arena = null;
                    arena._owners--;
                    arena.CloseIfUnused();
                }
                DrainRetired();
            }

            private void EnsureOwner()
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw Errors.Create(ErrorCode.Session);
            }
        }

        internal sealed class CodeAllocation
        {
            internal CodeArena? _arena;
            private bool _published;
            private bool _resourcesSealed;
            internal bool _retired;
            private List<IDisposable>? _resources;
            internal int Offset { get; }
            internal int Bytes { get; }
            internal int ReservedBytes { get; }
            internal CodeAllocation(CodeArena arena, int offset, int bytes, int reserved)
            {
                _arena = arena;
                Offset = offset;
                Bytes = bytes;
                ReservedBytes = reserved;
            }

            internal nint Address
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            // Ownership transfers only after this call returns successfully.
            // Service-library leases and unwind registrations follow code lifetime.
            internal void AttachResource(IDisposable resource)
            {
                ArgumentNullException.ThrowIfNull(resource);
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_resourcesSealed || _retired) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= []).Add(resource);
                }
            }

            internal void ReserveResources(int count)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (count < 0 || _resourcesSealed) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= new List<IDisposable>(count)).EnsureCapacity(count);
                }
            }

            internal void SealResources()
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (!_published) throw Errors.Create(ErrorCode.Code);
                    _resourcesSealed = true;
                }
            }

            internal nint EntryAddress
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        if (!_resourcesSealed) throw Errors.Create(ErrorCode.Code);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            internal bool TryReleaseResources(out Exception? error)
            {
                error = null;
                List<IDisposable>? resources = _resources;
                if (resources is null) return true;
                for (int i = resources.Count - 1; i >= 0; i--)
                    try { resources[i].Dispose(); resources[i] = null!; }
                    catch (Exception current) { error ??= current; }
                int retained = 0;
                for (int i = 0; i < resources.Count; i++)
                    if (resources[i] is { } resource) resources[retained++] = resource;
                if (retained != resources.Count) resources.RemoveRange(retained, resources.Count - retained);
                if (retained == 0) _resources = null;
                return retained == 0;
            }

            internal void Publish(ReadOnlySpan<byte> code)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_published || _retired || code.Length != Bytes)
                        throw Errors.Create(ErrorCode.Code);
                    _arena._memory.Write(Offset, code);
                    _published = true;
                }
            }

            // The caller must remove dispatch entries and incoming links first.
            // This action executes before any address can become reusable.
            // Every binding must already be unpublished before the last code lease is released.
            internal void Retire()
            {
                lock (Gate)
                {
                    CodeArena? arena = _arena;
                    if (arena is null || _retired) return;
                    // Queue/range capacity was reserved by the cold Allocate() path.
                    arena.ReleaseRange(this);
                }
                DrainRetired();
            }

        }
    }
    internal readonly record struct DispatchGeometry(int AddressBits, int AlignmentShift)
    {
        internal int Levels => Math.Max(1, checked((AddressBits - AlignmentShift +
            Limits.DispatchIndexBits - 1) / Limits.DispatchIndexBits));
        internal void Validate()
        {
            if (AddressBits < 1 || AddressBits > Limits.AddressBits ||
                AlignmentShift < 0 || AlignmentShift > AddressBits || AlignmentShift >= Limits.AddressBits)
                throw Errors.Create(ErrorCode.Layout);
        }
    }

    internal sealed unsafe class NativeAddressTable : IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly DispatchGeometry _geometry;
        private readonly nint _missing;
        private readonly nint[] _empty;
        private readonly List<nint> _allocations = [];
        private readonly List<nint> _leaves = [];
        private nint _root;
        private bool _disposed;
        internal DispatchGeometry Geometry => _geometry;
        internal nint Address { get { EnsureOwner(); return _root; } }

        internal NativeAddressTable(ExecutionStorage execution,
            DispatchGeometry geometry, nint missingEntry)
        {
            ArgumentNullException.ThrowIfNull(execution);
            _ = execution.IsExecuting;
            geometry.Validate();
            if (missingEntry == 0) throw Errors.Create(ErrorCode.Code);
            _execution = execution;
            _geometry = geometry;
            _missing = missingEntry;
            _empty = new nint[geometry.Levels];
            try
            {
                _empty[0] = AllocateTable(_missing, false);
                for (int level = 1; level < _empty.Length; level++)
                    _empty[level] = AllocateTable(_empty[level - 1], false);
                _root = AllocateTable(_empty.Length == 1 ? _missing : _empty[^2],
                    _empty.Length == 1);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Domain selection fixes mode, variant, memory view and continuation.
        // The native path indexes this root using only the guest PC.
        internal nint SlotAddress(ulong pc)
        {
            EnsureOwner();
            return (nint)Slot(pc, true);
        }

        internal void Publish(ulong pc, nint entry)
        {
            EnsureOwner();
            if (entry == 0) throw Errors.Create(ErrorCode.Code);
            Volatile.Write(ref *Slot(pc, true), entry);
        }

        internal void Revoke(ulong pc)
        {
            EnsureOwner();
            nint* slot = Slot(pc, false);
            if (Volatile.Read(ref *slot) == _missing) return;
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            Volatile.Write(ref *slot, _missing);
        }

        internal void Clear()
        {
            EnsureOwner();
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            foreach (nint leaf in _leaves)
                for (int i = 0; i < Limits.DispatchEntries; i++)
                    Volatile.Write(ref ((nint*)leaf)[i], _missing);
        }

        private nint* Slot(ulong pc, bool create)
        {
            if ((_geometry.AddressBits < Limits.AddressBits &&
                    (pc >> _geometry.AddressBits) != 0) ||
                (pc & ((1UL << _geometry.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _geometry.AlignmentShift;
            nint table = _root;
            for (int level = _geometry.Levels - 1; level > 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                ref nint cell = ref ((nint*)table)[part];
                nint child = Volatile.Read(ref cell);
                if (create && child == _empty[level - 1])
                {
                    child = AllocateTable(level == 1 ? _missing : _empty[level - 2], level == 1);
                    Volatile.Write(ref cell, child);
                }
                table = child;
            }
            return &((nint*)table)[(int)(index & Limits.DispatchMask)];
        }

        private nint AllocateTable(nint fill, bool leaf)
        {
            _allocations.EnsureCapacity(checked(_allocations.Count + 1));
            if (leaf) _leaves.EnsureCapacity(checked(_leaves.Count + 1));
            nuint bytes = checked((nuint)Limits.DispatchEntries * (nuint)sizeof(nint));
            nint table = (nint)NativeMemory.Alloc(bytes);
            if (table == 0) throw new OutOfMemoryException();
            _allocations.Add(table);
            new Span<nint>((void*)table, Limits.DispatchEntries).Fill(fill);
            if (leaf) _leaves.Add(table);
            return table;
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _thread)
                throw Errors.Create(ErrorCode.Session);
        }

        ~NativeAddressTable() { ReleaseAllocations(); }
        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            ReleaseAllocations();
            GC.SuppressFinalize(this);
        }
        internal void ReleaseAllocations()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                foreach (nint allocation in _allocations)
                    NativeMemory.Free((void*)allocation);
            }
            finally
            {
                _allocations.Clear();
                _leaves.Clear();
                _root = 0;
            }
        }
    }

}
