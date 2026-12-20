using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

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
            Sh4Machine.LockMemoryRegion((nuint)(AicaInterface.Ram + address), size);
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            size = Math.Min(Sh4Machine.Platform.AramSize - address, size) & ~PageMask;
            Sh4Machine.UnlockMemoryRegion((nuint)(AicaInterface.Ram + address), size);
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4Machine.UntagMemoryPointer(pointer) - Sh4Machine.UntagMemoryPointer((nuint)AicaInterface.Ram);
            if (offset >= Sh4Machine.Platform.AramSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }

    internal sealed partial class ElanRamWatcher
    {
        protected override partial void ProtectMemory(uint address, uint size)
        {
            if (HollyChip.GraphicsElanRamSize != 0)
            {
                size = Math.Min(HollyChip.GraphicsElanRamSize - address, size) & ~PageMask;
                Sh4Machine.LockMemoryRegion((nuint)(HollyChip.GraphicsElanRam + address), size);
            }
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            if (HollyChip.GraphicsElanRamSize != 0)
            {
                size = Math.Min(HollyChip.GraphicsElanRamSize - address, size) & ~PageMask;
                Sh4Machine.UnlockMemoryRegion((nuint)(HollyChip.GraphicsElanRam + address), size);
            }
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4Machine.UntagMemoryPointer(pointer) - Sh4Machine.UntagMemoryPointer((nuint)HollyChip.GraphicsElanRam);
            if (offset >= HollyChip.GraphicsElanRamSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }
}
