using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private readonly VramWatcher Vram;
    private readonly AicaRamWatcher Aram;

    private static uint PageMask => (uint)Environment.SystemPageSize - 1;

    internal sealed class VramWatcher(DreamcastMemoryMap owner) : Sh4Machine.MemoryWatcher
    {
        private readonly DreamcastMemoryMap _owner = owner;
        protected override void ProtectMemory(uint address, uint size)
        {
            _owner.ProtectVram(address, Math.Min(_owner._sh4.Platform.VramSize - address, size) & ~PageMask);
        }

        protected override void UnprotectMemory(uint address, uint size)
        {
            _owner.UnprotectVram(address, Math.Min(_owner._sh4.Platform.VramSize - address, size) & ~PageMask);
        }

        protected override uint GetMemoryOffset(nuint pointer) => _owner._sh4.GetProtectedMemoryOffset(pointer);

        protected override byte* GetMemoryPage(uint address) => _owner._holly.VideoRamPointer + address;
    }

    internal sealed class AicaRamWatcher(DreamcastMemoryMap owner) : Sh4Machine.MemoryWatcher
    {
        private readonly DreamcastMemoryMap _owner = owner;
        protected override byte* GetMemoryPage(uint address) => _owner._aica.Ram + address;

        protected override void ProtectMemory(uint address, uint size)
        {
            size = Math.Min(_owner._sh4.Platform.AramSize - address, size) & ~PageMask;
            Sh4Machine.LockMemoryRegion((nuint)(_owner._aica.Ram + address), size);
        }

        protected override void UnprotectMemory(uint address, uint size)
        {
            size = Math.Min(_owner._sh4.Platform.AramSize - address, size) & ~PageMask;
            Sh4Machine.UnlockMemoryRegion((nuint)(_owner._aica.Ram + address), size);
        }

        protected override uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4Machine.UntagMemoryPointer(pointer) - Sh4Machine.UntagMemoryPointer((nuint)_owner._aica.Ram);
            if (offset >= _owner._sh4.Platform.AramSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }

    public bool HandleWriteFault(nuint address)
    {
        if (!_sh4.RollbackEnabled)
            return false;
        if (_sh4.HandleWatchedRamWrite(address))
        {
            _sh4.HandleRamWriteAccess(address);
            return true;
        }
        if (Vram.Hit(address))
        {
            _holly.HandleGraphicsMemoryWrite(address);
            return true;
        }
        return Aram.Hit(address);
    }

    public void ProtectWatchedMemory()
    {
        if (!_sh4.RollbackEnabled)
            return;
        Vram.Protect();
        _sh4.ProtectWatchedRam();
        Aram.Protect();
    }

    public void UnprotectWatchedMemory()
    {
        Vram.Unprotect();
        _sh4.UnprotectWatchedRam();
        Aram.Unprotect();
    }

    public void ResetMemoryWatch()
    {
        Vram.Reset();
        _sh4.ResetRamWatch();
        Aram.Reset();
    }
}
