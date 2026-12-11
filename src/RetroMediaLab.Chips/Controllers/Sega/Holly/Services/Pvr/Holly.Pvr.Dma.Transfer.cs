using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyPvrDma
{
    private void DoPvrDma()
    {
        uint source = _holly.SB_PDSTAR;
        uint destination = _holly.SB_PDSTAP;
        uint length = _holly.SB_PDLEN;
        IHollyMemory memory = _holly.Host;
        uint[] dmaRegisters = _holly.Host.Dma.Registers;
        uint operation = dmaRegisters[16];

        if (HollyBusConstants.DmaOperationValue != (operation & HollyBusConstants.DmaOperationMask))
        {
            Trace.TraceInformation($"{HollyDiagnostics.DMACDMAORHasInvalidSettings}{operation:X}{HollyDiagnostics.Separator}");
            _holly.SB_PDST = 0;
            return;
        }

        uint first = HollyBusConstants.DmaRamProtectionBase | ((_holly.SB_PDAPRO & HollyBusConstants.ProtectionAreaMask) << 20);
        uint end = HollyBusConstants.DmaRamProtectionEndBase + (((_holly.SB_PDAPRO >> 8) & HollyBusConstants.ProtectionAreaMask) << 20);
        _holly.SB_PDSTARD = source;
        _holly.SB_PDSTAPD = destination;
        _holly.SB_PDLEND = 0;
        if (source < first || source >= end || (source >> 26) != 3)
        {
            _holly.SB_PDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDmaInvalidAddress);
            return;
        }
        uint allowed = Math.Min(length, end - source);
        Debug.WriteLine($"{HollyDiagnostics.PVRDMA}{source:x}{HollyDiagnostics.Space}{(_holly.SB_PDDIR != 0 ? HollyDiagnostics.ReadArrow : HollyDiagnostics.WriteArrow)}{HollyDiagnostics.Space}{destination:x}{HollyDiagnostics.LengthLabel}{length:x}");
        if (_holly.SB_PDDIR != 0)
            memory.CopyBlockWithoutMmu(source, destination, allowed);
        else
            memory.CopyBlockWithoutMmu(destination, source, allowed);

        _holly.SB_PDSTARD += allowed;
        _holly.SB_PDSTAPD += allowed;
        _holly.SB_PDLEND = allowed;
        if (allowed < length)
        {
            _holly.SB_PDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDmaOverrun);
            return;
        }

        dmaRegisters[0] = source + length;
        dmaRegisters[3] |= 2;
        dmaRegisters[2] = 0;
        _holly.SB_PDST = 0;
        _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDma);
    }

    private void WriteSbPvrDmaStart(uint address, uint data)
    {
        if ((data & 1) != 0)
        {
            _holly.SB_PDST = 1;
            DoPvrDma();
        }
    }

}
