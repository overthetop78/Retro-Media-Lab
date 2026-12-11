using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private void WriteDmaStart(uint address, uint data, uint enable, uint start, uint source, uint destination,
        uint length, uint direction, HollyInterruptId interrupt, HollyInterruptId invalidAddressInterrupt,
        HollyInterruptId overrunInterrupt, string logTag)
    {
        ref uint enableReg = ref _holly.Register32(enable);
        ref uint startReg = ref _holly.Register32(start);
        ref uint sourceReg = ref _holly.Register32(source);
        ref uint destinationReg = ref _holly.Register32(destination);
        ref uint lengthReg = ref _holly.Register32(length);
        uint directionReg = _holly.Register32(direction);

        if ((data & 1) == 0 || (enableReg & 1) == 0 || (startReg & 1) != 0)
            return;

        uint src = sourceReg;
        uint dst = destinationReg;
        uint len = TransferLength(lengthReg);

        if (!CheckStar(src))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.InvalidSrcAddress}{src:x8}");
            startReg = 0;
            enableReg = 0;
            _holly.Interrupts.RaiseInterrupt(invalidAddressInterrupt);
            return;
        }

        if (!CheckStag(dst))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.InvalidDstAddress}{dst:x8}");
            startReg = 0;
            enableReg = 0;
            _holly.Interrupts.RaiseInterrupt(invalidAddressInterrupt);
            return;
        }

        if (!CheckStarRange(src, len))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.OverrunAddress}{src:x8}{HollyDiagnostics.LengthLabel}{len:x}");
            startReg = 0;
            enableReg = 0;
            _holly.Interrupts.RaiseInterrupt(overrunInterrupt);
            return;
        }

        if (directionReg == 1)
            (src, dst) = (dst, src);

#if HOLLY_DMA_TRACE
        Debug.WriteLine($"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}{HollyDiagnostics.SourceLabel}{src:X}{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
#endif
        startReg = 1;
        if (!PrepareBlock(start, sourceReg, destinationReg, lengthReg)) return;
        _holly.Host.CopyBlockWithoutMmu(dst, src, len);
        if (startReg == 0) return;

        if ((lengthReg & HollyBusConstants.DmaLengthControlBit) != 0)
            enableReg = 0;
        else
            enableReg = 1;

        uint debug = DebugAddress(start);
        _holly.Register32(debug) = (destinationReg + len) & HollyBusConstants.PhysicalBurstAddressMask;
        _holly.Register32(debug + RootCounterOffset) = (sourceReg + len) & HollyBusConstants.PhysicalBurstAddressMask;
        _holly.Register32(debug + LengthCounterOffset) = lengthReg & TransferLengthMask;
        startReg = 0;
        _holly.Interrupts.RaiseInterrupt(interrupt);
    }

    private void WriteSbAdst(uint address, uint data)
    {
        if ((data & 1) == 1 && (_holly.SB_ADST & 1) == 0)
        {
            if (_holly.SB_ADEN == 1)
            {
                uint src = _holly.SB_ADSTAR;
                uint dst = _holly.SB_ADSTAG;
                uint len = TransferLength(_holly.SB_ADLEN);

                if (!CheckStar(src))
                {
                    Trace.TraceInformation($"{HollyDiagnostics.AICADMAInvalidSrcAddress}{src:x8}");
                    _holly.SB_ADST = 0;
                    _holly.SB_ADEN = 0;
                    _holly.Interrupts.RaiseInterrupt(AicaInvalidAddress);
                    return;
                }

                if (!CheckStag(dst))
                {
                    Trace.TraceInformation($"{HollyDiagnostics.AICADMAInvalidDstAddress}{dst:x8}");
                    _holly.SB_ADST = 0;
                    _holly.SB_ADEN = 0;
                    _holly.Interrupts.RaiseInterrupt(AicaInvalidAddress);
                    return;
                }

                if (!CheckStarRange(src, len))
                {
                    Trace.TraceInformation($"{HollyDiagnostics.AICADMAOverrunAddress}{src:x8}{HollyDiagnostics.LengthLabel}{len:x}");
                    _holly.SB_ADST = 0;
                    _holly.SB_ADEN = 0;
                    _holly.Interrupts.RaiseInterrupt(AicaOverrun);
                    return;
                }

                if (_holly.SB_ADDIR == 1)
                {
                    (src, dst) = (dst, src);
#if HOLLY_DMA_TRACE
                    Debug.WriteLine($"{HollyDiagnostics.AICADMASBADDIR1DMAReadTo0x}{dst:X}{HollyDiagnostics.From0x}{src:X}{HollyDiagnostics.Space}{_holly.SB_ADLEN:x}{HollyDiagnostics.Bytes}");
#endif
                }
                else
                {
#if HOLLY_DMA_TRACE
                    Debug.WriteLine($"{HollyDiagnostics.AICADMASBADDIR0DMAWriteTo0x}{dst:X}{HollyDiagnostics.From0x}{src:X}{HollyDiagnostics.Space}{_holly.SB_ADLEN:x}{HollyDiagnostics.Bytes}");
#endif
                }

                int cycles = checked((int)((ulong)len * (_holly.Host.Frequency / 2 / G2BusClock)));
                _holly.SB_ADST = 1;
                if (!PrepareBlock(SB_ADST_addr, _holly.SB_ADSTAR, _holly.SB_ADSTAG, _holly.SB_ADLEN)) return;
                _holly.Host.CopyBlockWithoutMmu(dst, src, len);
                if ((_holly.SB_ADST & 1) == 0 || _holly.SB_ADEN == 0) return;
                _holly.SB_ADSTARD = (_holly.SB_ADSTAR + len) & HollyBusConstants.PhysicalBurstAddressMask;
                _holly.SB_ADSTAGD = (_holly.SB_ADSTAG + len) & HollyBusConstants.PhysicalBurstAddressMask;
                _holly.SB_ADLEND = 0;
                _holly.SB_ADSUSP &= ~HollyBusConstants.SuspendStatusBitUnsigned;

                if (cycles <= ImmediateTransferCycles)
                    DmaEndScheduled(0, 0, 0, 0);
                else
                    _holly.Host.Request(_schedulerId, cycles);
            }
        }
    }

    private uint ReadSbAdst(uint address) => _holly.SB_ADST & 1;

}
