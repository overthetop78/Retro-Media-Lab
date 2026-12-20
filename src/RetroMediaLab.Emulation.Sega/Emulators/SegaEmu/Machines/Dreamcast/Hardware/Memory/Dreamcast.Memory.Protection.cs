using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private void ProtectVram(uint address, uint size)
    {
        address &= _holly.VideoRamMask;
        if (_sh4.NativeMemoryBase != 0)
        {
            Sh4Machine.LockMemoryRegion(_sh4.NativeMemoryBase + 0x04000000 + address, size);
            if (_holly.VideoRamSize == 0x800000)
                Sh4Machine.LockMemoryRegion(_sh4.NativeMemoryBase + 0x04000000 + address + _holly.VideoRamSize, size);
        }
        else
        {
            Sh4Machine.LockMemoryRegion((nuint)_holly.VideoRamPointer + address, size);
        }
    }

    internal void UnprotectVram(uint address, uint size)
    {
        if ((nuint)_holly.VideoRamPointer == 0)
            return;

        address &= _holly.VideoRamMask;
        if (_sh4.NativeMemoryBase != 0)
        {
            Sh4Machine.UnlockMemoryRegion(_sh4.NativeMemoryBase + 0x04000000 + address, size);
            if (_holly.VideoRamSize == 0x800000)
                Sh4Machine.UnlockMemoryRegion(_sh4.NativeMemoryBase + 0x04000000 + address + _holly.VideoRamSize, size);
        }
        else
        {
            Sh4Machine.UnlockMemoryRegion((nuint)_holly.VideoRamPointer + address, size);
        }
    }

}
