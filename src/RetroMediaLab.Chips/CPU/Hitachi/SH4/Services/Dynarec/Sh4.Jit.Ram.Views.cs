using System.Runtime.ExceptionServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private sealed class RamPage(nint host, uint physical, bool writable)
    {
        internal readonly nint Host = host;
        internal readonly uint Physical = physical;
        internal bool Writable = writable;
        internal bool Installed;
    }
    private readonly Dictionary<uint, RamPage> _ramPages = [];
    private readonly Dictionary<uint, HashSet<uint>> _ramAliases = [];
    private readonly HashSet<uint> _pendingRamPages = [];
    private bool RamViewsAllowed => _driver.AddressSpace.DirectRamAccessActive;

    private void QueueRamRange(uint address, uint bytes)
    {
        if (bytes == 0 || !RamViewsAllowed) return;
        uint pageBytes = 1u << N.DependencyPageShift;
        ulong end = (ulong)address + bytes;
        if (end > (ulong)uint.MaxValue + 1) return;
        for (ulong page = address & ~(pageBytes - 1); page < end; page += pageBytes)
        {
            uint guest = (uint)page;
            if ((guest >> N.VirtualRegionShift) == N.ControlRegion || !Sh4AddressSpace.IsOnRam(guest)) continue;
            if (_ramPages.TryGetValue(guest, out RamPage? entry) && entry.Installed) continue;
            _pendingRamPages.Add(guest);
        }
    }

    internal void SynchronizeRamMode()
    {
        EnsureOwner();
        if (!RamViewsAllowed) ReleaseRamViews(unmap: true);
    }

    private void PublishPendingRamPages()
    {
        SynchronizeRamMode();
        if (_pendingRamPages.Count == 0 || !RamViewsAllowed) return;
        J.MemoryContext memory = _memory ?? throw new InvalidOperationException(N.StateError);
        uint pageBytes = 1u << N.DependencyPageShift;
        foreach (uint guest in _pendingRamPages)
        {
            if (!Sh4AddressSpace.TryGetDirectCodeView(guest, pageBytes, out nint host)) continue;
            uint physical = _driver.CanonicalCodeAddress(guest);
            bool writable = !_driver.BlockManager.IsRamPageLocked(physical);
            if (_ramPages.TryGetValue(guest, out RamPage? old))
            {
                if (old.Installed && old.Host == host && old.Physical == physical && old.Writable == writable) continue;
                if (old.Installed) memory.Unmap(N.VirtualSpace, guest);
                RemoveRamAlias(guest, old.Physical);
                _ramPages.Remove(guest);
            }
            var entry = new RamPage(host, physical, writable);
            _ramPages.Add(guest, entry);
            if (!_ramAliases.TryGetValue(physical, out HashSet<uint>? aliases))
            {
                aliases = [];
                _ramAliases.Add(physical, aliases);
            }
            aliases.Add(guest);
            MapRamPage(memory, guest, entry, writable);
        }
        _pendingRamPages.Clear();
    }

    private static void MapRamPage(J.MemoryContext memory, uint guest, RamPage page, bool writable)
    {
        memory.Map(N.VirtualSpace, guest, new J.FastPage
        {
            Host = page.Host,
            Flags = J.PageFlags.Read | (writable ? J.PageFlags.Write : J.PageFlags.None),
            ValidBytes = 1u << N.DependencyPageShift,
            PhysicalSpace = N.CodeSpace,
            PhysicalAddress = page.Physical
        });
        page.Writable = writable;
        page.Installed = true;
    }

    private void RemoveRamAlias(uint guest, uint physical)
    {
        if (!_ramAliases.TryGetValue(physical, out HashSet<uint>? aliases)) return;
        aliases.Remove(guest);
        if (aliases.Count == 0) _ramAliases.Remove(physical);
    }

    internal void SetRamPageProtection(uint offset, uint bytes, bool locked)
    {
        EnsureOwner();
        if (_memory is not { } memory || bytes == 0) return;
        uint pageBytes = 1u << N.DependencyPageShift;
        ulong end = (ulong)offset + bytes;
        for (ulong cursor = offset & ~(pageBytes - 1); cursor < end; cursor += pageBytes)
        {
            uint physical = _driver.CanonicalCodeAddress(unchecked(N.MainRamBase + (uint)cursor));
            if (!_ramAliases.TryGetValue(physical, out HashSet<uint>? aliases)) continue;
            foreach (uint guest in aliases)
            {
                RamPage page = _ramPages[guest];
                if (!page.Installed || page.Writable == locked)
                    MapRamPage(memory, guest, page, writable: !locked);
            }
        }
    }

    internal void ReleaseRamViews(bool unmap)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (KeyValuePair<uint, RamPage> pair in _ramPages)
        {
            try
            {
                if (unmap && pair.Value.Installed && _memory is { } memory)
                    memory.Unmap(N.VirtualSpace, pair.Key);
                _ramPages.Remove(pair.Key);
                RemoveRamAlias(pair.Key, pair.Value.Physical);
            }
            catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
        }
        _pendingRamPages.Clear();
        failure?.Throw();
    }
}

internal sealed unsafe partial class Sh4RecompilerDriver
{
    internal void RefreshFastRamMode()
    {
        if (_portableFrontend is null) return;
        if (_portableRunning && _portableOwner != Environment.CurrentManagedThreadId)
        {
            InvalidateFromMemory();
            return;
        }
        _portableFrontend.SynchronizeRamMode();
    }

    internal void ChangeFastRamProtection(uint offset, uint bytes, bool locked)
    {
        if (_portableFrontend is null) return;
        if (_portableRunning && _portableOwner != Environment.CurrentManagedThreadId)
        {
            // La capture qui protège du code appartient au thread CPU.
            if (locked) throw new InvalidOperationException(N.StateError);
            InvalidateFromMemory();
            return;
        }
        _portableFrontend.SetRamPageProtection(offset, bytes, locked);
    }
}
