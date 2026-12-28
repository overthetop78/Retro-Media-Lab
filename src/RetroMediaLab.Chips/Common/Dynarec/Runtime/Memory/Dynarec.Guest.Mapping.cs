using System;
using System.Buffers;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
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
                // A zero length also rejects the unmapped sentinel before any host dereference.
                bool readable = (access & (PageAccess.Read | PageAccess.Device)) == PageAccess.Read;
                *native = new()
                {
                    Backing = (nint)backing.Native,
                    Permissions = access,
                    ReadableBytes = readable ? memory.Length : 0,
                    ReadHost = readable ? (nint)pin.Pointer : 0,
                    MappingVersion = NextVersion()
                };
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
    }
}
