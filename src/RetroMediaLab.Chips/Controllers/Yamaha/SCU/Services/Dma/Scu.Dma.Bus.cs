using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private static bool IsABus(uint addr)
    {
        addr &= 0xFFFFFFF;
        if (addr >= 0x2000000 && addr <= 0x58FFFFF)
            return true;
        return false;
    }

    private static bool IsBBus(uint addr)
    {
        addr &= 0xFFFFFFF;
        if (addr >= 0x5A00000 && addr <= 0x5F8011F)
            return true;
        return false;
    }

    private static bool IsCpuBus(uint addr)
    {
        addr &= 0xFFFFFFF;
        if (IsABus(addr))
            return false;
        if (IsBBus(addr))
            return false;
        return true;
    }

    private static int GetBusType(uint src, uint dst)
    {
        bool srcTypeA = IsABus(src);
        bool srcTypeB = IsBBus(src);
        bool srcTypeCpu = (!srcTypeA) && (!srcTypeB);
        bool dstTypeA = IsABus(dst);
        bool dstTypeB = IsBBus(dst);
        bool dstTypeCpu = (!dstTypeA) && (!dstTypeB);
        if (srcTypeA && dstTypeB)
            return DmaTransferAToB;
        if (srcTypeCpu && dstTypeB)
            return DmaTransferCpuToB;
        if (srcTypeA && dstTypeCpu)
            return DmaTransferAToCpu;
        if (srcTypeB && dstTypeCpu)
            return DmaTransferBToCpu;
        if (srcTypeCpu && dstTypeA)
            return DmaTransferCpuToA;
        if (srcTypeB && dstTypeA)
            return DmaTransferBToA;
        return 0;
    }
}
