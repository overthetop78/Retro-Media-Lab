using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Sh7095BscMemory DecodeBusMemory(int area, ushort bcr1)
    {
        if (area == 0) return (bcr1 & 0x0800) == 0 ? Sh7095BscMemory.Ordinary : Sh7095BscMemory.BurstRom;
        if (area == 1) return Sh7095BscMemory.Ordinary;
        int mode = bcr1 & 7;
        if (mode >= 6) throw new InvalidOperationException("Reserved BCR1 memory configuration.");
        if (area == 2) return mode is 4 or 5 ? Sh7095BscMemory.Sdram : Sh7095BscMemory.Ordinary;
        return mode switch { 1 or 5 => Sh7095BscMemory.Sdram, 2 => Sh7095BscMemory.Dram,
            3 => Sh7095BscMemory.PseudoSram, _ => Sh7095BscMemory.Ordinary };
    }

    private static int DecodeBusWidth(int area, Sh7095BscMemory memory, ushort bcr2, ushort mcr, int area0Width)
    {
        if (area == 0)
        {
            if (area0Width is not (1 or 2 or 4)) throw new InvalidOperationException("CS0 mode pins must select 8, 16 or 32 bits.");
            return area0Width;
        }
        if (memory is Sh7095BscMemory.Sdram or Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram)
            return (mcr & 0x40) == 0 ? 2 : 4;
        int code = bcr2 >> (area * 2) & 3;
        return code switch { 1 => 1, 2 => 2, 3 => 4,
            _ => throw new InvalidOperationException("Reserved BCR2 bus width.") };
    }

    private static int OrdinarySoftwareWaits(int area, ushort bcr1, ushort wcr)
    {
        int waits = wcr >> (area * 2) & 3;
        return waits < 3 ? waits : 3 + (bcr1 >> (area == 0 ? 4 : area == 1 ? 6 : 8) & 3);
    }

    private static int BusTurnaroundClocks(int area, bool write, int previousArea, bool previousWrite,
        ulong previousEnd, ulong start, ushort wcr)
    {
        if (previousArea < 0 || previousWrite || !write && area == previousArea) return 0;
        int idle = wcr >> (8 + previousArea * 2) & 3;
        if (idle == 3) throw new InvalidOperationException("Reserved WCR inter-access idle specification.");
        if (write) idle = Math.Max(1, idle);
        ulong gap = start > previousEnd ? start - previousEnd : 0;
        return gap >= (ulong)idle ? 0 : idle - (int)gap;
    }
}
