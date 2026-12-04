using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4Mmu
{
    private const int BucketCount = 4096;
    internal const int RecentMaskOffset = 8;
    internal const int RecentAddressOffset = 12;

    private struct LinkedTlbEntry
    {
        public Sh4TlbEntry Entry;
        public int Next;
    }

    // Hardware translations retain their physical UTLB slot. Only Windows CE
    // translations need the historical software cache, allocated on first use.
    private LinkedTlbEntry[] _fullTable = [];
    private int[] _entryBuckets = [];
    private int _fullTableSize;
    private int _freeEntry;
    private bool _recentWindowsCe;
    private bool _checkUnifiedOverlaps;
    private ulong _hardwareTranslationSlots;
    private readonly bool[] _windowsCeUnified = new bool[64];
    private readonly Sh4TlbEntry[] _publishedUnifiedEntries = new Sh4TlbEntry[64];

    private void InvalidateNativePages(in Sh4TlbEntry entry)
    {
        uint mask = PageMasks[entry.PageSize];
        uint firstPage = ((entry.VirtualPageNumber << 10) & mask) >> 12;
        uint lastPage = (((entry.VirtualPageNumber << 10) & mask) | ~mask) >> 12;
        Array.Clear(_addressLookupTable, (int)firstPage, (int)(lastPage - firstPage + 1));
    }

    private void RemoveCachedIdentity(in Sh4TlbEntry identity)
    {
        if (_entryBuckets.Length == 0)
            return;
        int bucket = BucketIndex(identity.VirtualPageNumber << 10, identity.PageSize);
        int previous = 0;
        int current = _entryBuckets[bucket];
        while (current != 0)
        {
            ref LinkedTlbEntry node = ref _fullTable[current - 1];
            int next = node.Next;
            if (node.Entry.VirtualPageNumber == identity.VirtualPageNumber
                && node.Entry.PageSize == identity.PageSize
                && node.Entry.Asid == identity.Asid && node.Entry.Shared == identity.Shared)
            {
                if (previous == 0)
                    _entryBuckets[bucket] = next;
                else
                    _fullTable[previous - 1].Next = next;
                node.Entry = default;
                node.Next = _freeEntry;
                _freeEntry = current;
            }
            else
                previous = current;
            current = next;
        }
    }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
    private unsafe struct RecentTranslation
    {
        [System.Runtime.InteropServices.FieldOffset(0)] internal Sh4TlbEntry* Entry;
        [System.Runtime.InteropServices.FieldOffset(RecentMaskOffset)] internal uint Mask;
        [System.Runtime.InteropServices.FieldOffset(RecentAddressOffset)] internal uint Address;
    }

    private readonly RecentTranslation[] _recent = GC.AllocateArray<RecentTranslation>(1, pinned: true);

    internal unsafe nuint RecentTranslationPointer
    {
        get
        {
            fixed (RecentTranslation* recent = _recent)
                return (nuint)recent;
        }
    }

    internal nuint PageTableEntryHighPointer => _registers.PageTableEntryHighPointer;

    private unsafe void SetRecent(ref Sh4TlbEntry entry, uint mask, uint address)
    {
        if (_checkUnifiedOverlaps)
        {
            _recent[0] = default;
            return;
        }
        fixed (Sh4TlbEntry* pointer = &entry)
            _recent[0] = new RecentTranslation { Entry = pointer, Mask = mask, Address = address };
    }

    private static int BucketIndex(uint address, int size) =>
        (int)(((address >> 20) ^ (address >> 12) ^ (address | ((uint)size << 8))) & (BucketCount - 1));

    private void CacheEntry(in Sh4TlbEntry entry)
    {
        if (_fullTable.Length == 0)
        {
            _fullTable = GC.AllocateArray<LinkedTlbEntry>(65536, pinned: true);
            _entryBuckets = new int[BucketCount];
        }
        if (_freeEntry == 0 && _fullTableSize >= _fullTable.Length)
            return;

        int bucket = BucketIndex(entry.VirtualPageNumber << 10, entry.PageSize);
        int slot;
        if (_freeEntry != 0)
        {
            slot = _freeEntry;
            _freeEntry = _fullTable[slot - 1].Next;
        }
        else
            slot = ++_fullTableSize;
        _fullTable[slot - 1].Entry = entry;
        _fullTable[slot - 1].Next = _entryBuckets[bucket];
        _entryBuckets[bucket] = slot;
    }

    private void FlushCache()
    {
        _fullTableSize = 0;
        _freeEntry = 0;
        _recentWindowsCe = false;
        Array.Clear(_entryBuckets);
        Array.Clear(_publishedUnifiedEntries);
        Array.Clear(_windowsCeUnified);
        _checkUnifiedOverlaps = false;
        _hardwareTranslationSlots = 0;
    }

    private int FindEntryByPageSize(uint address, int size)
    {
        if (_entryBuckets.Length == 0)
            return -1;
        int shift = size switch { 1 => 2, 2 => 6, 3 => 10, _ => 0 };
        uint vpn = address >> (10 + shift) << shift;
        int bucket = BucketIndex(vpn << 10, size);
        for (int index = _entryBuckets[bucket]; index != 0; index = _fullTable[index - 1].Next)
        {
            ref Sh4TlbEntry entry = ref _fullTable[index - 1].Entry;
            if (entry.PageSize == size && Match(address, entry))
                return _unifiedTlb.Length + index - 1;
        }

        return -1;
    }

    private int FindEntry(uint address)
    {
        for (ulong slots = _hardwareTranslationSlots; slots != 0; slots &= slots - 1)
        {
            int slot = System.Numerics.BitOperations.TrailingZeroCount(slots);
            if (Match(address, _unifiedTlb[slot]))
                return slot;
        }
        int index = FindEntryByPageSize(address, 0);
        if (index >= 0)
            return index;
        index = FindEntryByPageSize(address, 1);
        if (index >= 0)
            return index;
        index = FindEntryByPageSize(address, 2);
        return index >= 0 ? index : FindEntryByPageSize(address, 3);
    }

    private void RebuildFastCache()
    {
        _hardwareTranslationSlots = 0;
        for (int index = 0; index < _unifiedTlb.Length; index++)
        {
            ref Sh4TlbEntry entry = ref _unifiedTlb[index];
            _publishedUnifiedEntries[index] = entry;
            if (!entry.Valid)
                continue;
            if (_windowsCeUnified[index])
            {
                RemoveCachedIdentity(entry);
                CacheEntry(entry);
                continue;
            }
            _hardwareTranslationSlots |= 1UL << index;
        }
        RebuildHardwareOverlapState();
    }

    private void RebuildHardwareOverlapState()
    {
        _checkUnifiedOverlaps = false;
        for (ulong slots = _hardwareTranslationSlots; slots != 0; slots &= slots - 1)
        {
            int slot = System.Numerics.BitOperations.TrailingZeroCount(slots);
            ref readonly Sh4TlbEntry entry = ref _unifiedTlb[slot];
            for (ulong others = slots & (slots - 1); others != 0; others &= others - 1)
            {
                int other = System.Numerics.BitOperations.TrailingZeroCount(others);
                ref readonly Sh4TlbEntry candidate = ref _unifiedTlb[other];
                uint commonMask = PageMasks[entry.PageSize] & PageMasks[candidate.PageSize];
                if (((entry.VirtualPageNumber << 10) & commonMask)
                    == ((candidate.VirtualPageNumber << 10) & commonMask))
                {
                    _checkUnifiedOverlaps = true;
                    return;
                }
            }
        }
    }

    private bool SynchronizeUnifiedFast(int index) => SynchronizeUnifiedFastCore(index, windowsCe: false);

    private bool SynchronizeUnifiedFastCore(int index, bool windowsCe)
    {
        _windowsCeUnified[index] = windowsCe;
        ref Sh4TlbEntry entry = ref _unifiedTlb[index];
        if (entry.Valid && !windowsCe)
            _hardwareTranslationSlots |= 1UL << index;
        else
            _hardwareTranslationSlots &= ~(1UL << index);
        uint mask = PageMasks[entry.PageSize];
        entry.VirtualPageNumber &= mask >> 10;
        entry.PhysicalPageNumber &= mask >> 10;

        _recent[0] = default;
        _recentWindowsCe = false;
        InvalidateNativePages(_publishedUnifiedEntries[index]);
        InvalidateNativePages(entry);
        RemoveCachedIdentity(_publishedUnifiedEntries[index]);
        RemoveCachedIdentity(entry);
        _publishedUnifiedEntries[index] = entry;
        RebuildHardwareOverlapState();
        if (!entry.Valid)
            return true;

        SetRecent(ref entry, mask, entry.VirtualPageNumber << 10);

        if (!Enabled)
        {
            if ((entry.VirtualPageNumber & (0xFC000000 >> 10)) == (0xE0000000 >> 10))
            {
                uint queueIndex = (entry.VirtualPageNumber & 0x7FFFF) >> 10 & 0x3F;
                _storeQueueRemap[queueIndex] = entry.PhysicalPageNumber << 10;
            }
            else if ((_registers.MmuControl & 1) != 0
                && entry.VirtualPageNumber != 0x30040
                && entry.VirtualPageNumber != 0x30000
                && entry.Valid)
            {
                Enabled = true;
                Trace.TraceInformation("Enabling on-demand Full MMU support");
                SetState();
            }
        }

        return true;
    }

    private static void SynchronizeInstructionFast(int index)
    {
    }

    private unsafe Sh4MmuError LookupFast(uint address, out Sh4TlbEntry entry, out uint physicalAddress)
    {
        if (_checkUnifiedOverlaps)
        {
            int matches = 0;
            Sh4TlbEntry matched = default;
            for (int slot = 0; slot < _unifiedTlb.Length; slot++)
                if (!_windowsCeUnified[slot] && Match(address, _unifiedTlb[slot]))
                {
                    if (++matches > 1)
                    {
                        entry = default;
                        physicalAddress = 0;
                        return Sh4MmuError.TlbMultiHit;
                    }
                    matched = _unifiedTlb[slot];
                }
            if (matches == 1)
            {
                entry = matched;
                physicalAddress = (matched.PhysicalPageNumber << 10) | (address & ~PageMasks[matched.PageSize]);
                _recentWindowsCe = false;
                return Sh4MmuError.None;
            }
        }
        ref RecentTranslation translation = ref _recent[0];
        if (translation.Entry != null)
        {
            ref Sh4TlbEntry recent = ref *translation.Entry;
            if (translation.Address == (address & translation.Mask) && Match(address, recent))
            {
                entry = recent;
                physicalAddress = (recent.PhysicalPageNumber << 10) | (address & ~translation.Mask);
                return Sh4MmuError.None;
            }
        }

        int index = FindEntry(address);
        if (index >= 0)
        {
            bool windowsCe = index >= _unifiedTlb.Length;
            ref Sh4TlbEntry cached = ref (windowsCe
                ? ref _fullTable[index - _unifiedTlb.Length].Entry
                : ref _unifiedTlb[index]);
            entry = cached;
            uint mask = PageMasks[entry.PageSize];
            physicalAddress = (entry.PhysicalPageNumber << 10) | (address & ~mask);
            SetRecent(ref cached, mask, entry.VirtualPageNumber << 10);
            _recentWindowsCe = windowsCe;
            return Sh4MmuError.None;
        }

        int replacement = (int)(_registers.MmuControl >> 10 & 0x3F);
        ref Sh4TlbEntry resolved = ref _unifiedTlb[replacement];
        if (ResolveWindowsCeAddress(address, ref resolved))
        {
            _registers.PageTableEntryLow = resolved.Data;
            _registers.PageTableEntryAssistance = resolved.Assistance;
            _registers.PageTableEntryHigh = resolved.Address;
            SynchronizeUnifiedFastCore(replacement, windowsCe: true);
            _windowsCeUnified[replacement] = true;
            _recent[0] = default;
            _recentWindowsCe = true;
            RemoveCachedIdentity(resolved);
            CacheEntry(resolved);
            uint mask = PageMasks[resolved.PageSize];
            entry = resolved;
            physicalAddress = (resolved.PhysicalPageNumber << 10) | (address & ~mask);

            _context.CycleCounter -= 164;
            return Sh4MmuError.None;
        }

        entry = default;
        physicalAddress = 0;
        return Sh4MmuError.TlbMiss;
    }

    private Sh4MmuError TranslateDataFast(uint address, Sh4MmuAccess access, out uint physicalAddress)
    {
        physicalAddress = address;
        if (access == Sh4MmuAccess.DataWrite && (address & 0xFC000000) == 0xE0000000)
        {
            Sh4MmuError error = TranslateStoreQueue(address, access, out _);
            return error;
        }
        if ((address & 0x80000000) != 0 && !KernelMode)
            return Sh4MmuError.BadAddress;
        if (FastRegions[address >> 29] || (address & 0xFC000000) == 0x7C000000)
        {
            physicalAddress = address;
            return Sh4MmuError.None;
        }

        Sh4MmuError lookup = LookupFast(address, out Sh4TlbEntry entry, out physicalAddress);
        if (lookup == Sh4MmuError.None && !_recentWindowsCe)
        {
            Sh4MmuError protection = CheckDataProtection(entry, access);
            if (protection != Sh4MmuError.None)
                return protection;
        }
        if (lookup == Sh4MmuError.None && (physicalAddress & 0x1C000000) == 0x1C000000)
            physicalAddress |= 0xF0000000;
#if TRACE_WINCE_SYSCALLS
        if (lookup == Sh4MmuError.None)
            TraceResolvedWindowsCeString(address);
#endif
        return lookup;
    }

    private void FlushTableFast()
    {
        _recent[0] = default;
        FlushCache();
        FlushAddressLookupTable(full: true);
    }
}
