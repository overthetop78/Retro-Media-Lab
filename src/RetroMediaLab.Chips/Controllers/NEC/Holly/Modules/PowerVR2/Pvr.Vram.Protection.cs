using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrVramProtection
{
    private readonly PvrGraphicsModule _module;

    internal PvrVramProtection(PvrGraphicsModule module) => _module = module;

    private const uint PageSize = 4096;
    private const uint VramSizeMax = 16 * 1024 * 1024;
    private volatile List<PvrVramBlock?>[]? _vramLocks;
    internal readonly object VramLock = new();

    internal void InitializeVramLocks()
    {
        if (_vramLocks is not null)
            return;

        lock (VramLock)
        {
            if (_vramLocks is not null)
                return;

            var locks = new List<PvrVramBlock?>[VramSizeMax / PageSize];
            for (int i = 0; i < locks.Length; i++)
                locks[i] = [];
            _vramLocks = locks;
        }
    }

    internal void RemoveVramLock(PvrVramBlock block)
    {
        uint start = block.Start / PageSize;
        uint end = block.End / PageSize;
        for (uint i = start; i <= end; i++)
        {
            List<PvrVramBlock?> list = _vramLocks![i];
            for (int slot = 0; slot < list.Count; slot++)
            {
                if (list[slot] == block)
                    list[slot] = null;
            }
        }
    }

    internal void AddVramLock(PvrVramBlock block)
    {
        uint start = block.Start / PageSize;
        uint end = block.End / PageSize;
        for (uint i = start; i <= end; i++)
        {
            List<PvrVramBlock?> list = _vramLocks![i];
            if (list.Count == 0 || list.TrueForAll(static item => item is null))
                ProtectHostMemory(i * PageSize, PageSize);
            int slot = list.IndexOf(null);
            if (slot >= 0)
                list[slot] = block;
            else
                list.Add(block);
        }
    }

    internal void PrepareManagedWrite(uint offset, uint size)
    {
        if (!OperatingSystem.IsWindows() || _vramLocks is null || size == 0)
            return;
        lock (VramLock)
            PrepareManagedWriteLocked(offset, size);
    }

    // The caller must hold VramLock through preparation and the following memory write.
    internal void PrepareManagedWriteLocked(uint offset, uint size)
    {
        if (!OperatingSystem.IsWindows() || _vramLocks is null || size == 0)
            return;
        offset &= _module.VramMask;
        uint remaining = Math.Min(size, _module.VramSize);
        while (remaining != 0)
        {
            uint count = Math.Min(remaining, _module.VramSize - offset);
            uint end = offset + count - 1;
            for (uint page = offset & ~(PageSize - 1); page <= end; page += PageSize)
                if (_vramLocks[page / PageSize].Count != 0)
                    VramLockedWriteOffsetLocked(page);
            remaining -= count;
            offset = 0;
        }
    }

    internal bool VramLockedWriteOffset(nuint offset)
    {
        if (offset >= _module.VramSize || _vramLocks is null)
            return false;

        lock (VramLock)
            return VramLockedWriteOffsetLocked(offset);
    }

    private bool VramLockedWriteOffsetLocked(nuint offset)
    {
        nuint index = offset / PageSize;
        List<PvrVramBlock?> list = _vramLocks![(int)index];
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is { } vramLock)
            {
                vramLock.Texture.Invalidate();
                if (list[i] is not null)
                {
                    Trace.TraceError("Error : pvr is supposed to remove lock");
                    _module.Fail("Invalid state");
                }
            }
        }
        list.Clear();
        UnprotectHostMemory((uint)offset & ~(PageSize - 1), PageSize);
        return true;
    }

    internal bool VramLockedWrite(byte* address)
    {
        uint offset = GetHostOffset((nuint)address);
        if (offset == uint.MaxValue)
            return false;
        return VramLockedWriteOffset(offset);
    }

    private Action<uint, uint>? _protectHostMemory;
    private Action<uint, uint>? _unprotectHostMemory;
    private Func<nuint, uint>? _getHostOffset;


    internal void BindHostMemory(
        Action<uint, uint> protect,
        Action<uint, uint> unprotect,
        Func<nuint, uint> getOffset)
    {
        _protectHostMemory = protect;
        _unprotectHostMemory = unprotect;
        _getHostOffset = getOffset;
    }

    internal void UnbindHostMemory()
    {
        _protectHostMemory = null;
        _unprotectHostMemory = null;
        _getHostOffset = null;
    }

    internal void ProtectHostMemory(uint address, uint size) =>
        _protectHostMemory?.Invoke(address, size);

    internal void UnprotectHostMemory(uint address, uint size) =>
        _unprotectHostMemory?.Invoke(address, size);

    internal uint GetHostOffset(nuint address)
    {
        if (_getHostOffset is { } getOffset)
            return getOffset(address);

        nuint offset = address - (nuint)_module.VramPointer;
        return offset < _module.VramSize ? (uint)offset : uint.MaxValue;
    }

    internal bool HandleLockedWrite(nuint address) =>
        VramLockedWrite((byte*)address);
}
