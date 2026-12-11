using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private readonly VramWatcher Vram = new();
    private readonly AicaRamWatcher Aram = new();
    private readonly ElanRamWatcher ElanRam = new();

    internal sealed partial class AicaRamWatcher
    {
        protected override partial void ProtectMemory(uint address, uint size)
        {
            size = Math.Min(Sh4Machine.Platform.AramSize - address, size) & ~PageMask;
            Sh4VirtualMemory.LockRegion((nuint)(AicaInterface.Ram + address), size);
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            size = Math.Min(Sh4Machine.Platform.AramSize - address, size) & ~PageMask;
            Sh4VirtualMemory.UnlockRegion((nuint)(AicaInterface.Ram + address), size);
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4VirtualMemory.Untag(pointer) - Sh4VirtualMemory.Untag((nuint)AicaInterface.Ram);
            if (offset >= Sh4Machine.Platform.AramSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }

    internal sealed partial class ElanRamWatcher
    {
        protected override partial void ProtectMemory(uint address, uint size)
        {
            if (PvrMemory.ElanRamSize != 0)
            {
                size = Math.Min(PvrMemory.ElanRamSize - address, size) & ~PageMask;
                Sh4VirtualMemory.LockRegion((nuint)(PvrMemory.ElanRam + address), size);
            }
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            if (PvrMemory.ElanRamSize != 0)
            {
                size = Math.Min(PvrMemory.ElanRamSize - address, size) & ~PageMask;
                Sh4VirtualMemory.UnlockRegion((nuint)(PvrMemory.ElanRam + address), size);
            }
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4VirtualMemory.Untag(pointer) - Sh4VirtualMemory.Untag((nuint)PvrMemory.ElanRam);
            if (offset >= PvrMemory.ElanRamSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }
}
