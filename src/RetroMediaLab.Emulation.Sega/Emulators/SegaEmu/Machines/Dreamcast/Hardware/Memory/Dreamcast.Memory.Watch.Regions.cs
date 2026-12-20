using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private readonly VramWatcher Vram;
    private readonly AicaRamWatcher Aram;
    private readonly ElanRamWatcher ElanRam;

    internal sealed partial class AicaRamWatcher
    {
        protected override partial void ProtectMemory(uint address, uint size)
        {
            size = Math.Min(_owner._sh4.Platform.AramSize - address, size) & ~PageMask;
            Sh4Machine.LockMemoryRegion((nuint)(_owner._aica.Ram + address), size);
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            size = Math.Min(_owner._sh4.Platform.AramSize - address, size) & ~PageMask;
            Sh4Machine.UnlockMemoryRegion((nuint)(_owner._aica.Ram + address), size);
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4Machine.UntagMemoryPointer(pointer) - Sh4Machine.UntagMemoryPointer((nuint)_owner._aica.Ram);
            if (offset >= _owner._sh4.Platform.AramSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }

    internal sealed partial class ElanRamWatcher
    {
        protected override partial void ProtectMemory(uint address, uint size)
        {
            if (_owner._holly.GraphicsElanRamSize != 0)
            {
                size = Math.Min(_owner._holly.GraphicsElanRamSize - address, size) & ~PageMask;
                Sh4Machine.LockMemoryRegion((nuint)(_owner._holly.GraphicsElanRam + address), size);
            }
        }

        protected override partial void UnprotectMemory(uint address, uint size)
        {
            if (_owner._holly.GraphicsElanRamSize != 0)
            {
                size = Math.Min(_owner._holly.GraphicsElanRamSize - address, size) & ~PageMask;
                Sh4Machine.UnlockMemoryRegion((nuint)(_owner._holly.GraphicsElanRam + address), size);
            }
        }

        protected override partial uint GetMemoryOffset(nuint pointer)
        {
            nuint offset = Sh4Machine.UntagMemoryPointer(pointer) - Sh4Machine.UntagMemoryPointer((nuint)_owner._holly.GraphicsElanRam);
            if (offset >= _owner._holly.GraphicsElanRamSize)
                return uint.MaxValue;
            return (uint)offset;
        }
    }
}
