using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private static void ProtectVram(uint address, uint size)
    {
        address &= HollyChip.VideoRamMask;
        if (Sh4Machine.NativeMemoryBase != 0)
        {
            Sh4Machine.LockMemoryRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address, size);
            if (HollyChip.VideoRamSize == 0x800000)
                Sh4Machine.LockMemoryRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address + HollyChip.VideoRamSize, size);
        }
        else
        {
            Sh4Machine.LockMemoryRegion((nuint)HollyChip.VideoRamPointer + address, size);
        }
    }

    internal static void UnprotectVram(uint address, uint size)
    {
        if ((nuint)HollyChip.VideoRamPointer == 0)
            return;

        address &= HollyChip.VideoRamMask;
        if (Sh4Machine.NativeMemoryBase != 0)
        {
            Sh4Machine.UnlockMemoryRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address, size);
            if (HollyChip.VideoRamSize == 0x800000)
                Sh4Machine.UnlockMemoryRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address + HollyChip.VideoRamSize, size);
        }
        else
        {
            Sh4Machine.UnlockMemoryRegion((nuint)HollyChip.VideoRamPointer + address, size);
        }
    }

}
