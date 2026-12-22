using System.Runtime.ExceptionServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private sealed class RamPage(nint host, uint physical, bool writable)
    {
        internal readonly nint Host = host;
        internal readonly uint Physical = physical;
        internal readonly NativeMemoryView View = new(host,
            1 << Sh4CompilationConstants.DependencyPageShift);
        internal bool Writable = writable;
        internal bool Installed;
    }
    private readonly Dictionary<uint, NativeMemoryView> _ramReadViews = [];
    private int RamReadPageShift => Math.Min(Sh4CompilationConstants.DirectReadRegionShift,
        System.Numerics.BitOperations.Log2(_driver.AddressSpace.RamSize));
    private readonly Dictionary<uint, RamPage> _ramPages = [];
    private readonly Dictionary<uint, HashSet<uint>> _ramAliases = [];
    private readonly HashSet<uint> _pendingRamPages = [];
    private bool RamViewsAllowed => _driver.AddressSpace.DirectRamAccessActive;

    private void QueueRamRange(uint address, uint bytes)
    {
        if (bytes == 0 || !RamViewsAllowed) return;
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong end = (ulong)address + bytes;
        if (end > (ulong)uint.MaxValue + 1) return;
        for (ulong page = address & ~(pageBytes - 1); page < end; page += pageBytes)
        {
            uint guest = (uint)page;
            if ((guest >> Sh4CompilationConstants.VirtualRegionShift) == Sh4CompilationConstants.ControlRegion || !Sh4AddressSpace.IsOnRam(guest)) continue;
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
        Dynarec.GuestMemory memory = _memory ?? throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        foreach (uint guest in _pendingRamPages)
        {
            uint readBytes = 1u << RamReadPageShift;
            uint readGuest = guest & ~(readBytes - 1);
            if (!_ramReadViews.ContainsKey(readGuest) &&
                _driver.AddressSpace.TryGetDirectCodeView(readGuest, readBytes, out nint readHost))
            {
                var view = new NativeMemoryView(readHost, checked((int)readBytes));
                try
                {
                    memory.MapRom(Sh4CompilationConstants.RamReadSpace, readGuest, view.Memory);
                    _ramReadViews.Add(readGuest, view);
                }
                catch
                {
                    ((IDisposable)view).Dispose();
                    throw;
                }
            }
            if (!_driver.AddressSpace.TryGetDirectCodeView(guest, pageBytes, out nint host)) continue;
            uint physical = _driver.CanonicalCodeAddress(guest);
            bool writable = !_driver.BlockManager.IsRamPageLocked(physical);
            if (_ramPages.TryGetValue(guest, out RamPage? old))
            {
                if (old.Installed && old.Host == host && old.Physical == physical && old.Writable == writable) continue;
                if (old.Installed) memory.Unmap(Sh4CompilationConstants.VirtualSpace, guest);
                RemoveRamAlias(guest, old.Physical);
                _ramPages.Remove(guest);
                ((IDisposable)old.View).Dispose();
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

    private static void MapRamPage(Dynarec.GuestMemory memory, uint guest, RamPage page, bool writable)
    {
        if (writable)
            memory.MapRam(Sh4CompilationConstants.VirtualSpace, guest, page.View.Memory);
        else
            memory.MapRom(Sh4CompilationConstants.VirtualSpace, guest, page.View.Memory);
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
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong end = (ulong)offset + bytes;
        for (ulong cursor = offset & ~(pageBytes - 1); cursor < end; cursor += pageBytes)
        {
            uint physical = _driver.CanonicalCodeAddress(unchecked(Sh4CompilationConstants.MainRamBase + (uint)cursor));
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
        foreach (KeyValuePair<uint, NativeMemoryView> pair in _ramReadViews)
        {
            try
            {
                if (unmap && _memory is { } memory)
                    memory.Unmap(Sh4CompilationConstants.RamReadSpace, pair.Key);
                ((IDisposable)pair.Value).Dispose();
                _ramReadViews.Remove(pair.Key);
            }
            catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
        }
        foreach (KeyValuePair<uint, RamPage> pair in _ramPages)
        {
            try
            {
                if (unmap && pair.Value.Installed && _memory is { } memory)
                    memory.Unmap(Sh4CompilationConstants.VirtualSpace, pair.Key);
                ((IDisposable)pair.Value.View).Dispose();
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
            if (locked) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            InvalidateFromMemory();
            return;
        }
        _portableFrontend.SetRamPageProtection(offset, bytes, locked);
    }
}
