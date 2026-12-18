using System.Runtime.ExceptionServices;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed class Sh4BlockManager(Sh4RecompilerDriver driver, Sh4AddressSpace addressSpace)
{
    private bool[] _unprotected = [];
    private bool[] _locked = [];
    private uint PageBytes => addressSpace.PageSize;
    private int PageIndex(uint address) => checked((int)((address & addressSpace.RamMask) / PageBytes));

    internal void Initialize()
    {
        int count = checked((int)(addressSpace.MaximumRamSize / PageBytes));
        _unprotected = new bool[count];
        _locked = new bool[count];
    }

    internal void PrepareCapturedBlock(Sh4RuntimeBlockInfo block)
    {
        block.ReadOnly = false;
        if (_locked.Length == 0 || !Sh4AddressSpace.IsOnRam(block.Address) ||
            (block.Address & N.FirstRamWindowMask) == N.MainRamBase)
            return;
        ulong end = (ulong)block.Address + block.GuestCodeSize;
        uint first = block.Address & ~addressSpace.PageMask;
        for (ulong page = first; page < end; page += PageBytes)
            if (_unprotected[PageIndex((uint)page)]) return;
        block.ReadOnly = true;
        for (ulong page = first; page < end; page += PageBytes)
            if (!_locked[PageIndex((uint)page)]) LockPage((uint)page, PageBytes);
    }

    internal bool IsRamPageProtected(uint address)
        => _unprotected.Length != 0 && !_unprotected[PageIndex(address)];

    internal bool IsRamPageLocked(uint address)
        => _locked.Length != 0 && _locked[PageIndex(address)];

    internal void LockPage(uint address, uint bytes)
    {
        address &= addressSpace.RamMask - addressSpace.PageMask;
        driver.ChangeFastRamProtection(address, bytes, locked: true);
        SetRamProtection(address, bytes, true);
        TrackProtection(address, bytes, true);
    }

    internal void UnlockPage(uint address, uint bytes)
    {
        address &= addressSpace.RamMask - addressSpace.PageMask;
        SetRamProtection(address, bytes, false);
        TrackProtection(address, bytes, false);
        driver.ChangeFastRamProtection(address, bytes, locked: false);
    }

    private void TrackProtection(uint address, uint bytes, bool locked)
    {
        if (bytes == 0) return;
        int first = checked((int)(address / PageBytes));
        int end = checked((int)Math.Min((ulong)_locked.Length,
            ((ulong)address + bytes + PageBytes - 1) / PageBytes));
        if (first < end) Array.Fill(_locked, locked, first, end - first);
    }

    private void SetRamProtection(uint offset, uint bytes, bool readOnly)
    {
        if (bytes == 0) return;
#if !SH4_SWITCH
        if (addressSpace.VirtualMemoryEnabled)
        {
            nuint start = addressSpace.RamBase + N.MainRamBase + offset;
            uint ramBytes = addressSpace.RamSize;
            for (uint mirror = 0; mirror < N.RamMirrorBytes; mirror += ramBytes)
                Protect(start + mirror);
            return;
        }
#endif
        Protect(addressSpace.RamBuffer + offset);
        void Protect(nuint address)
        {
            if (readOnly) addressSpace.LockRegion(address, bytes);
            else addressSpace.UnlockRegion(address, bytes);
        }
    }

    internal void RamWriteAccess(uint address)
    {
        if (_locked.Length == 0) return;
        address &= addressSpace.RamMask;
        int index = PageIndex(address);
        if (_unprotected[index] && !_locked[index]) return;
        _unprotected[index] = true;
        driver.NotifyCodeWrite(N.MainRamBase + (uint)index * PageBytes, PageBytes);
        UnlockPage(address, PageBytes);
    }

    internal void PrepareManagedWrite(nuint pointer, uint bytes)
    {
        if (bytes == 0 || _locked.Length == 0) return;
        uint start = GetRamOffset(pointer);
        if (start == uint.MaxValue) return;
        ulong last = (ulong)start + bytes - 1;
        for (ulong page = start & ~(PageBytes - 1); page <= last; page += PageBytes)
            if (_locked[PageIndex((uint)page)]) RamWriteAccess((uint)page);
    }

    internal uint GetRamOffset(nuint pointer)
    {
#if !SH4_SWITCH
        if (addressSpace.VirtualMemoryEnabled)
        {
            nuint offset = pointer - addressSpace.RamBase;
            if (offset >= N.MainRamWindowEnd || !Sh4AddressSpace.IsOnRam((uint)offset)) return uint.MaxValue;
            return (uint)offset & addressSpace.RamMask;
        }
#endif
        nuint offsetInBuffer = Sh4VirtualMemory.Untag(pointer) - Sh4VirtualMemory.Untag(addressSpace.RamBuffer);
        return offsetInBuffer < addressSpace.RamSize ? (uint)offsetInBuffer : uint.MaxValue;
    }

    internal bool RamWriteAccess(nuint pointer)
    {
        uint offset = GetRamOffset(pointer);
        if (offset == uint.MaxValue) return false;
        RamWriteAccess(offset);
        return true;
    }

    internal static bool HandleRamWriteAccess(nuint pointer)
        => Sh4RecompilerDriver.Current is { } current && current.BlockManager.RamWriteAccess(pointer);

    internal void Reset()
    {
        ExceptionDispatchInfo? failure = null;
        int first = Array.IndexOf(_locked, true);
        while (first >= 0)
        {
            int end = first + 1;
            while (end < _locked.Length && _locked[end]) end++;
            try
            {
                SetRamProtection((uint)first * PageBytes, (uint)(end - first) * PageBytes, false);
                Array.Clear(_locked, first, end - first);
            }
            catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
            first = end < _locked.Length ? Array.IndexOf(_locked, true, end) : -1;
        }
        failure?.Throw();
    }

    internal void Terminate()
    {
        try { Reset(); }
        finally { _unprotected = []; _locked = []; }
    }
}
