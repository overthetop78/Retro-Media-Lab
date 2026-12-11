using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private static void ProtectVram(uint address, uint size)
    {
        address &= PvrMemory.VramMask;
        if (Sh4Machine.NativeMemoryBase != 0)
        {
            Sh4VirtualMemory.LockRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address, size);
            if (PvrMemory.VramSize == 0x800000)
                Sh4VirtualMemory.LockRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address + PvrMemory.VramSize, size);
        }
        else
        {
            Sh4VirtualMemory.LockRegion((nuint)PvrMemory.VramPointer + address, size);
        }
    }

    internal static void UnprotectVram(uint address, uint size)
    {
        if ((nuint)PvrMemory.VramPointer == 0)
            return;

        address &= PvrMemory.VramMask;
        if (Sh4Machine.NativeMemoryBase != 0)
        {
            Sh4VirtualMemory.UnlockRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address, size);
            if (PvrMemory.VramSize == 0x800000)
                Sh4VirtualMemory.UnlockRegion(Sh4Machine.NativeMemoryBase + 0x04000000 + address + PvrMemory.VramSize, size);
        }
        else
        {
            Sh4VirtualMemory.UnlockRegion((nuint)PvrMemory.VramPointer + address, size);
        }
    }

}
