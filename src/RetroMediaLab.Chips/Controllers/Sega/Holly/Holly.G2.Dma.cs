using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal static class HollyG2Dma
{
    private const int Sh4MainClock = 200_000_000;
    private const int G2BusClock = 25_000_000;
    private static int _schedulerId = -1;
    internal static int SchedulerId => _schedulerId;

    private static int DmaEndScheduled(int tag, int cycles, int jitter, nint argument)
    {
        uint length = SB_ADLEN & 0x7FFFFFFF;
        if ((SB_ADLEN & 0x80000000) != 0)
            SB_ADEN = 0;
        else
            SB_ADEN = 1;

        SB_ADSTAR += length;
        SB_ADSTAG += length;
        SB_ADST = 0;
        SB_ADLEN = 0;
        SB_ADSUSP |= 0x10;
        HollyInterruptController.RaiseInterrupt(SpuDma);
        return 0;
    }

    private static bool CheckStag(uint address)
    {
#if SH4_STRICT_MODE
        uint area = (address >> 26) & 7;
        return area == 0 || area == 5;
#else
        return true;
#endif
    }

    private static bool CheckStar(uint address)
    {
#if SH4_STRICT_MODE
        uint area = (address >> 26) & 7;
        return area == 3 || area == 1;
#else
        return true;
#endif
    }

    private static bool CheckStarOverrun(uint address)
    {
#if SH4_STRICT_MODE
        uint bottom = (((SB_G2APRO >> 8) & 0x7F) << 20) | 0x08000000;
        uint top = ((SB_G2APRO & 0x7F) << 20) | 0x080FFFE0;
        return address >= bottom && address <= top;
#else
        return true;
#endif
    }

    private static void WriteDmaStart(uint address, uint data, uint enable, uint start, uint source, uint destination,
        uint length, uint direction, HollyInterruptId interrupt, HollyInterruptId invalidAddressInterrupt,
        HollyInterruptId overrunInterrupt, string logTag)
    {
        ref uint enableReg = ref Register32(enable);
        ref uint startReg = ref Register32(start);
        ref uint sourceReg = ref Register32(source);
        ref uint destinationReg = ref Register32(destination);
        ref uint lengthReg = ref Register32(length);
        uint directionReg = Register32(direction);

        if ((data & 1) == 0 || enableReg == 0)
            return;

        uint src = sourceReg;
        uint dst = destinationReg;
        uint len = lengthReg & 0x7FFFFFFF;

        if (!CheckStar(src))
        {
            Trace.TraceInformation($"{logTag}: Invalid src address {src:x8}");
            startReg = 0;
            enableReg = 0;
            HollyInterruptController.RaiseInterrupt(invalidAddressInterrupt);
            return;
        }

        if (!CheckStag(dst))
        {
            Trace.TraceInformation($"{logTag}: Invalid dst address {dst:x8}");
            startReg = 0;
            enableReg = 0;
            HollyInterruptController.RaiseInterrupt(invalidAddressInterrupt);
            return;
        }

        if (!CheckStarOverrun(src) || !CheckStarOverrun(src + len - 1))
        {
            Trace.TraceInformation($"{logTag}: Overrun address {src:x8} len {len:x}");
            startReg = 0;
            enableReg = 0;
            HollyInterruptController.RaiseInterrupt(overrunInterrupt);
            return;
        }

        if (directionReg == 1)
            (src, dst) = (dst, src);

        Debug.WriteLine($"{logTag}: DMA Write to {dst:X} from {src:X} {len} bytes");
        Sh4DreamcastRuntime.AddressSpace.CopyBlockWithoutMmu(dst, src, len);

        if ((lengthReg & 0x80000000) != 0)
            enableReg = 0;
        else
            enableReg = 1;

        sourceReg += len;
        destinationReg += len;
        startReg = 0;
        lengthReg = 0;
        HollyInterruptController.RaiseInterrupt(interrupt);
    }

    private static void WriteSbAdst(uint address, uint data)
    {
        if ((data & 1) == 1 && (SB_ADST & 1) == 0)
        {
            if (SB_ADEN == 1)
            {
                uint src = SB_ADSTAR;
                uint dst = SB_ADSTAG;
                uint len = SB_ADLEN & 0x7FFFFFFF;

                if (!CheckStar(src))
                {
                    Trace.TraceInformation($"AICA-DMA : Invalid src address {src:x8}");
                    SB_ADST = 0;
                    SB_ADEN = 0;
                    HollyInterruptController.RaiseInterrupt(AicaInvalidAddress);
                    return;
                }

                if (!CheckStag(dst))
                {
                    Trace.TraceInformation($"AICA-DMA : Invalid dst address {dst:x8}");
                    SB_ADST = 0;
                    SB_ADEN = 0;
                    HollyInterruptController.RaiseInterrupt(AicaInvalidAddress);
                    return;
                }

                if (!CheckStarOverrun(src) || !CheckStarOverrun(src + len - 1))
                {
                    Trace.TraceInformation($"AICA-DMA : Overrun address {src:x8} len {len:x}");
                    SB_ADST = 0;
                    SB_ADEN = 0;
                    HollyInterruptController.RaiseInterrupt(AicaOverrun);
                    return;
                }

                if (SB_ADDIR == 1)
                {
                    (src, dst) = (dst, src);
                    Debug.WriteLine($"AICA-DMA : SB_ADDIR==1 DMA Read to 0x{dst:X} from 0x{src:X} {SB_ADLEN:x} bytes");
                }
                else
                {
                    Debug.WriteLine($"AICA-DMA : SB_ADDIR==0:DMA Write to 0x{dst:X} from 0x{src:X} {SB_ADLEN:x} bytes");
                }

                Sh4DreamcastRuntime.AddressSpace.CopyBlockWithoutMmu(dst, src, len);
                SB_ADST = 1;
                SB_ADSUSP &= ~0x10u;

                int cycles = unchecked((int)(len * (Sh4MainClock / 2 / G2BusClock)));
                if (cycles <= 512)
                    DmaEndScheduled(0, 0, 0, 0);
                else
                    Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, cycles);
            }
        }
    }

    private static uint ReadSbAdst(uint address)
    {
        if ((SB_ISTNRM & (1u << (byte)SpuDma)) != 0 && (SB_ADST & 2) == 0)
        {
            SB_ADST |= 2;
            return 1;
        }
        else
        {
            SB_ADST &= ~2u;
            return SB_ADST;
        }
    }

    private static void WriteSbStag(uint address, uint data, uint stag, HollyInterruptId invalidAddressInterrupt, string logTag)
    {
        ref uint stagReg = ref Registers.Registers[(int)((stag - SB_BASE) / 4)];
        stagReg = data & 0x1FFFFFE0;

        if (!CheckStag(data))
        {
            Trace.TraceInformation($"{logTag} Write_SB_STAG: Invalid address {data:x8}");
            HollyInterruptController.RaiseInterrupt(invalidAddressInterrupt);
        }
    }

    private static void WriteSbStar(uint address, uint data, uint star, HollyInterruptId invalidAddressInterrupt, string logTag)
    {
        ref uint starReg = ref Registers.Registers[(int)((star - SB_BASE) / 4)];
        starReg = data & 0x1FFFFFE0;

        if (!CheckStar(data))
        {
            Trace.TraceInformation($"{logTag} Write_SB_STAR: Invalid address {data:x8}");
            HollyInterruptController.RaiseInterrupt(invalidAddressInterrupt);
        }
    }

    private static void WriteSbG2Apro(uint address, uint data)
    {
        if ((data >> 16) == 0x4659)
            SB_G2APRO = data & 0x00007F7F;
    }

    internal const string AicaTag = "G2-AICA DMA";
    internal const string Ext1Tag = "G2-EXT1 DMA";
    internal const string Ext2Tag = "G2-EXT2 DMA";
    internal const string DdevTag = "G2-DDev DMA";

    internal static void Init()
    {
        Registers.SetHandlers(SB_ADST_addr, ReadSbAdst, WriteSbAdst);
        Registers.SetWriteHandler<uint>(SB_ADSTAR_addr, (a, d) => WriteSbStar(a, d, SB_ADSTAR_addr, AicaInvalidAddress, AicaTag));
        Registers.SetWriteHandler<uint>(SB_ADSTAG_addr, (a, d) => WriteSbStag(a, d, SB_ADSTAG_addr, AicaInvalidAddress, AicaTag));

        Registers.SetWriteHandler<uint>(SB_E1ST_addr, (a, d) => WriteDmaStart(a, d, SB_E1EN_addr, SB_E1ST_addr, SB_E1STAR_addr,
            SB_E1STAG_addr, SB_E1LEN_addr, SB_E1DIR_addr, ExtDma1, Ext1InvalidAddress, Ext1Overrun, Ext1Tag));
        Registers.SetWriteHandler<uint>(SB_E1STAR_addr, (a, d) => WriteSbStar(a, d, SB_E1STAR_addr, Ext1InvalidAddress, Ext1Tag));
        Registers.SetWriteHandler<uint>(SB_E1STAG_addr, (a, d) => WriteSbStag(a, d, SB_E1STAG_addr, Ext1InvalidAddress, Ext1Tag));

        Registers.SetWriteHandler<uint>(SB_E2ST_addr, (a, d) => WriteDmaStart(a, d, SB_E2EN_addr, SB_E2ST_addr, SB_E2STAR_addr,
            SB_E2STAG_addr, SB_E2LEN_addr, SB_E2DIR_addr, ExtDma2, Ext2InvalidAddress, Ext2Overrun, Ext2Tag));
        Registers.SetWriteHandler<uint>(SB_E2STAR_addr, (a, d) => WriteSbStar(a, d, SB_E2STAR_addr, Ext2InvalidAddress, Ext2Tag));
        Registers.SetWriteHandler<uint>(SB_E2STAG_addr, (a, d) => WriteSbStag(a, d, SB_E2STAG_addr, Ext2InvalidAddress, Ext2Tag));

        Registers.SetWriteHandler<uint>(SB_DDST_addr, (a, d) => WriteDmaStart(a, d, SB_DDEN_addr, SB_DDST_addr, SB_DDSTAR_addr,
            SB_DDSTAG_addr, SB_DDLEN_addr, SB_DDDIR_addr, DevDma, DevInvalidAddress, DevOverrun, DdevTag));
        Registers.SetWriteHandler<uint>(SB_DDSTAR_addr, (a, d) => WriteSbStar(a, d, SB_DDSTAR_addr, DevInvalidAddress, DdevTag));
        Registers.SetWriteHandler<uint>(SB_DDSTAG_addr, (a, d) => WriteSbStag(a, d, SB_DDSTAG_addr, DevInvalidAddress, DdevTag));

        Registers.SetWriteOnly<uint>(SB_G2APRO_addr, WriteSbG2Apro);
        _schedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, DmaEndScheduled);
    }

    internal static void Reset(bool hard)
    {
        if (hard)
        {
            SB_ADST = 0;
            SB_G2APRO = 0x7F00;
        }
    }

    internal static void Term()
    {
        Sh4DreamcastRuntime.Scheduler.Unregister(_schedulerId);
        _schedulerId = -1;
    }

}
