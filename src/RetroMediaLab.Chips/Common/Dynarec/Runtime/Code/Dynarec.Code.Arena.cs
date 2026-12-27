using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class CodeArena
    {
        private CodeArena(int bytes)
        {
            _free.EnsureCapacity(1);
            _memory = ExecutableMemory.Create(bytes);
            _free.Add(new(0, bytes));
        }

        internal static ArenaOwner Acquire(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            var arena = new CodeArena(bytes);
            try
            {
                var owner = new ArenaOwner(arena);
                arena._owners = 1;
                return owner;
            }
            catch
            {
                arena.CloseIfUnused();
                throw;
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

        private void DrainRetired()
        {
            CodeArena arena = this;
            int remaining;
            lock (Gate)
            {
                if (_active != 0 || _draining || _retired.Count == 0)
                    return;
                arena._draining = true;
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
        }
    }
}
