using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private static uint PageSize => (uint)Environment.SystemPageSize;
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

    internal sealed partial class AicaRamWatcher(DreamcastMemoryMap owner) : Sh4Machine.MemoryWatcher
    {
        private readonly DreamcastMemoryMap _owner = owner;
        protected override partial void ProtectMemory(uint address, uint size);

        protected override partial void UnprotectMemory(uint address, uint size);

        protected override partial uint GetMemoryOffset(nuint pointer);

        protected override byte* GetMemoryPage(uint address) => _owner._aica.Ram + address;
    }

    internal sealed partial class ElanRamWatcher(DreamcastMemoryMap owner) : Sh4Machine.MemoryWatcher
    {
        private readonly DreamcastMemoryMap _owner = owner;
        protected override partial void ProtectMemory(uint address, uint size);

        protected override partial void UnprotectMemory(uint address, uint size);

        protected override partial uint GetMemoryOffset(nuint pointer);

        protected override byte* GetMemoryPage(uint address) => _owner._holly.GraphicsElanRam + address;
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
        if ((_sh4.Platform.System == Sh4PlatformSystem.Naomi2) && ElanRam.Hit(address))
            return true;
        return Aram.Hit(address);
    }

    public void ProtectWatchedMemory()
    {
        if (!_sh4.RollbackEnabled)
            return;
        Vram.Protect();
        _sh4.ProtectWatchedRam();
        Aram.Protect();
        ElanRam.Protect();
    }

    public void UnprotectWatchedMemory()
    {
        Vram.Unprotect();
        _sh4.UnprotectWatchedRam();
        Aram.Unprotect();
        ElanRam.Unprotect();
    }

    public void ResetMemoryWatch()
    {
        Vram.Reset();
        _sh4.ResetRamWatch();
        Aram.Reset();
        ElanRam.Reset();
    }
}
