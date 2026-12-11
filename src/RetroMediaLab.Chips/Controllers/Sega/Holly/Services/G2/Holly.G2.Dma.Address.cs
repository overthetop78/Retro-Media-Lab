using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private bool CheckStag(uint address)
    {
        uint area = (address >> 26) & 7;
        return area == 0 || area == 5;
    }

    private bool CheckStar(uint address)
    {
        uint area = (address >> 26) & 7;
        return area == 3 || area == 1;
    }

    private bool CheckStarOverrun(uint address)
    {
        if (((address >> 26) & 7) == 1)
            return true;
        uint bottom = (((_holly.SB_G2APRO >> 8) & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionBase;
        uint top = ((_holly.SB_G2APRO & HollyBusConstants.ProtectionAreaMask) << 20) | HollyBusConstants.DmaRamProtectionLastBurst;
        return address >= bottom && (address & HollyBusConstants.PhysicalBurstAddressMask) <= top;
    }

    private bool CheckStarRange(uint address, uint length)
    {
        if (!CheckStarOverrun(address)) return false;
        ulong end = (ulong)address + length - 1;
        return end <= uint.MaxValue && CheckStar((uint)end)
            && (address >> 26) == ((uint)end >> 26)
            && CheckStarOverrun((uint)end);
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
