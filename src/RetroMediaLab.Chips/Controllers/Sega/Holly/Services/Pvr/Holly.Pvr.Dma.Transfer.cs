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
        uint length = _holly.SB_PDLEN == 0 ? MaximumTransferLength : _holly.SB_PDLEN;
        IHollyMemory memory = _holly.Host;
        uint[] dmaRegisters = _holly.Host.Dma.Registers;
        uint operation = dmaRegisters[DmaOperationIndex];

        if (HollyBusConstants.DmaOperationValue != (operation & HollyBusConstants.DmaOperationMask))
        {
            Trace.TraceInformation($"{HollyDiagnostics.DMACDMAORHasInvalidSettings}{operation:X}{HollyDiagnostics.Separator}");
            _holly.SB_PDST = 0;
            return;
        }

        uint first = HollyBusConstants.DmaRamProtectionBase | (((_holly.SB_PDAPRO >> 8) & HollyBusConstants.ProtectionAreaMask) << 20);
        uint end = HollyBusConstants.DmaRamProtectionEndBase + ((_holly.SB_PDAPRO & HollyBusConstants.ProtectionAreaMask) << 20);
        _holly.SB_PDSTARD = source;
        _holly.SB_PDSTAPD = destination;
        _holly.SB_PDLEND = 0;
        if ((source >> 26) != 3 || (destination >> 26) != 1)
        {
            _holly.SB_PDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDmaInvalidAddress);
            return;
        }
        if (source < first || source >= end || length > end - source)
        {
            _holly.SB_PDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDmaOverrun);
            return;
        }
        uint allowed = length;
#if HOLLY_DMA_TRACE
        Debug.WriteLine($"{HollyDiagnostics.PVRDMA}{source:x}{HollyDiagnostics.Space}{(_holly.SB_PDDIR != 0 ? HollyDiagnostics.ReadArrow : HollyDiagnostics.WriteArrow)}{HollyDiagnostics.Space}{destination:x}{HollyDiagnostics.LengthLabel}{length:x}");
#endif
        if (_holly.SB_PDDIR != 0)
            memory.CopyBlockWithoutMmu(source, destination, allowed);
        else
            memory.CopyBlockWithoutMmu(destination, source, allowed);
        if (_holly.SB_PDST == 0 || _holly.SB_PDEN == 0) return;

        _holly.SB_PDSTARD += allowed;
        _holly.SB_PDSTAPD += allowed;
        _holly.SB_PDLEND = allowed;
        dmaRegisters[Channel0SourceIndex] = source + length;
        dmaRegisters[Channel0ControlIndex] |= 2;
        dmaRegisters[Channel0CountIndex] = 0;
        _holly.SB_PDST = 0;
        _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrDma);
    }

    private void WriteSbPvrDmaStart(uint address, uint data)
    {
        if ((data & 1) != 0 && (_holly.SB_PDEN & 1) != 0 && _holly.SB_PDST == 0
            && (_holly.SB_PDTSEL & 1) == 0)
        {
            _holly.SB_PDST = 1;
            DoPvrDma();
        }
    }

    private bool _hardwareTriggerActive;

    internal void InterruptRaised(byte type, uint mask)
    {
        if (_hardwareTriggerActive || _holly.SB_PDST != 0 || (_holly.SB_PDEN & 1) == 0
            || (_holly.SB_PDTSEL & 1) == 0) return;
        uint trigger = type switch
        {
            0 => _holly.SB_PDTNRM & _holly.SB_ISTNRM,
            1 => _holly.SB_PDTEXT & _holly.SB_ISTEXT,
            _ => 0
        };
        if ((trigger & mask) == 0) return;
        _hardwareTriggerActive = true;
        try
        {
            _holly.SB_PDST = 1;
            DoPvrDma();
        }
        finally { _hardwareTriggerActive = false; }
    }

}
