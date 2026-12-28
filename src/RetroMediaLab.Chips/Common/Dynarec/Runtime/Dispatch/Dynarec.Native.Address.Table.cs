using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed unsafe class NativeAddressTable : IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly DispatchGeometry _geometry;
        private readonly nint _missing;
        private readonly nint[] _empty;
        private readonly List<nint> _allocations = [];
#if RML_DYNAREC_COUNTERS
        internal int AllocatedTables => _allocations.Count;
        internal ulong AllocatedBytes => (ulong)_allocations.Count * (ulong)_geometry.EntriesPerTable * (ulong)IntPtr.Size;
#endif
        private nint _root;
        private bool _disposed;
        internal DispatchGeometry CompilationDispatch => _geometry.Bind(this);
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
            _empty = new nint[geometry.Levels - 1];
            try
            {
                if (_empty.Length != 0) _empty[0] = AllocateTable(_missing);
                for (int level = 1; level < _empty.Length; level++)
                    _empty[level] = AllocateTable(_empty[level - 1]);
                _root = AllocateTable(_empty.Length == 0 ? _missing : _empty[^1]);
            }
            catch
            {
                try { ReleaseAllocations(); }
                finally { GC.SuppressFinalize(this); }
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

        private nint* Slot(ulong pc, bool create)
        {
            if ((_geometry.AddressBits < Limits.AddressBits &&
                    (pc >> _geometry.AddressBits) != 0) ||
                (pc & ((1UL << _geometry.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _geometry.AlignmentShift;
            nint table = _root;
            if (_geometry.DirectEntries != 0)
            {
                if (index >= (ulong)_geometry.DirectEntries) throw Errors.Create(ErrorCode.Code);
                return &((nint*)table)[(int)index];
            }
            for (int level = _geometry.Levels - 1; level > 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                ref nint cell = ref ((nint*)table)[part];
                nint child = Volatile.Read(ref cell);
                if (create && child == _empty[level - 1])
                {
                    child = AllocateTable(level == 1 ? _missing : _empty[level - 2]);
                    Volatile.Write(ref cell, child);
                }
                table = child;
            }
            return &((nint*)table)[(int)(index & Limits.DispatchMask)];
        }

        private nint AllocateTable(nint fill)
        {
            _allocations.EnsureCapacity(checked(_allocations.Count + 1));
            nuint bytes = checked((nuint)_geometry.EntriesPerTable * (nuint)sizeof(nint));
            nint table = (nint)NativeMemory.Alloc(bytes);
            if (table == 0) throw new OutOfMemoryException();
            _allocations.Add(table);
            new Span<nint>((void*)table, _geometry.EntriesPerTable).Fill(fill);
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
                _root = 0;
            }
        }
    }
}
