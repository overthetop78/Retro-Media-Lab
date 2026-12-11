using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private static uint PageSize => (uint)Environment.SystemPageSize;
    private static uint PageMask => (uint)Environment.SystemPageSize - 1;

    internal sealed class VramWatcher : Sh4MemoryWatch.Watcher
    {
        protected override void ProtectMemory(uint address, uint size)
        {
            ProtectVram(address, Math.Min(Sh4Machine.Platform.VramSize - address, size) & ~PageMask);
        }

        protected override void UnprotectMemory(uint address, uint size)
        {
            UnprotectVram(address, Math.Min(Sh4Machine.Platform.VramSize - address, size) & ~PageMask);
        }

        protected override uint GetMemoryOffset(nuint pointer) => Sh4Machine.GetProtectedMemoryOffset(pointer);

        protected override byte* GetMemoryPage(uint address) => PvrMemory.VramPointer + address;
    }

    internal sealed partial class AicaRamWatcher : Sh4MemoryWatch.Watcher
    {
        protected override partial void ProtectMemory(uint address, uint size);

        protected override partial void UnprotectMemory(uint address, uint size);

        protected override partial uint GetMemoryOffset(nuint pointer);

        protected override byte* GetMemoryPage(uint address) => AicaInterface.Ram + address;
    }

    internal sealed partial class ElanRamWatcher : Sh4MemoryWatch.Watcher
    {
        protected override partial void ProtectMemory(uint address, uint size);

        protected override partial void UnprotectMemory(uint address, uint size);

        protected override partial uint GetMemoryOffset(nuint pointer);

        protected override byte* GetMemoryPage(uint address) => PvrMemory.ElanRam + address;
    }

    public bool HandleWriteFault(nuint address)
    {
        if (!Sh4Machine.RollbackEnabled)
            return false;
        if (Sh4MemoryWatch.Ram.Hit(address))
        {
            Sh4Machine.HandleRamWriteAccess(address);
            return true;
        }
        if (Vram.Hit(address))
        {
            PvrMemory.HandleLockedWrite(address);
            return true;
        }
        if ((Sh4Machine.Platform.System == Sh4PlatformSystem.Naomi2) && ElanRam.Hit(address))
            return true;
        return Aram.Hit(address);
    }

    public void ProtectWatchedMemory()
    {
        if (!Sh4Machine.RollbackEnabled)
            return;
        Vram.Protect();
        Sh4MemoryWatch.Ram.Protect();
        Aram.Protect();
        ElanRam.Protect();
    }

    public void UnprotectWatchedMemory()
    {
        Vram.Unprotect();
        Sh4MemoryWatch.Ram.Unprotect();
        Aram.Unprotect();
        ElanRam.Unprotect();
    }

    public void ResetMemoryWatch()
    {
        Vram.Reset();
        Sh4MemoryWatch.Ram.Reset();
        Aram.Reset();
        ElanRam.Reset();
    }
}
