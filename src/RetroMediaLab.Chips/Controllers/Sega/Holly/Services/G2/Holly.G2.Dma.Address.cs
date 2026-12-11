using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private bool CheckStag(uint address)
    {
#if SH4_STRICT_MODE
        uint area = (address >> 26) & 7;
        return area == 0 || area == 5;
#else
        return true;
#endif
    }

    private bool CheckStar(uint address)
    {
#if SH4_STRICT_MODE
        uint area = (address >> 26) & 7;
        return area == 3 || area == 1;
#else
        return true;
#endif
    }

    private bool CheckStarOverrun(uint address)
    {
#if SH4_STRICT_MODE
        uint bottom = (((_holly.SB_G2APRO >> 8) & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionBase;
        uint top = ((_holly.SB_G2APRO & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionLastBurst;
        return address >= bottom && address <= top;
#else
        return true;
#endif
    }

    private void WriteSbStag(uint address, uint data, uint stag, HollyInterruptId invalidAddressInterrupt, string logTag)
    {
        ref uint stagReg = ref _holly.Registers.Registers[(int)((stag - SB_BASE) / 4)];
        stagReg = data & HollyBusConstants.PhysicalBurstAddressMask;

        if (!CheckStag(data))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.WriteSBSTAGInvalidAddress}{data:x8}");
            _holly.Interrupts.RaiseInterrupt(invalidAddressInterrupt);
        }
    }

    private void WriteSbStar(uint address, uint data, uint star, HollyInterruptId invalidAddressInterrupt, string logTag)
    {
        ref uint starReg = ref _holly.Registers.Registers[(int)((star - SB_BASE) / 4)];
        starReg = data & HollyBusConstants.PhysicalBurstAddressMask;

        if (!CheckStar(data))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.WriteSBSTARInvalidAddress}{data:x8}");
            _holly.Interrupts.RaiseInterrupt(invalidAddressInterrupt);
        }
    }

    private void WriteSbG2Apro(uint address, uint data)
    {
        if ((data >> 16) == HollyBusConstants.G2ProtectionSignature)
            _holly.SB_G2APRO = data & HollyBusConstants.ProtectionRangeMask;
    }


}
