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

        if ((data & 1) == 0 || enableReg == 0)
            return;

        uint src = sourceReg;
        uint dst = destinationReg;
        uint len = lengthReg & HollyBusConstants.DmaLengthMask;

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

        if (!CheckStarOverrun(src) || !CheckStarOverrun(src + len - 1))
        {
            Trace.TraceInformation($"{logTag}{HollyDiagnostics.OverrunAddress}{src:x8}{HollyDiagnostics.LengthLabel}{len:x}");
            startReg = 0;
            enableReg = 0;
            _holly.Interrupts.RaiseInterrupt(overrunInterrupt);
            return;
        }

        if (directionReg == 1)
            (src, dst) = (dst, src);

        Debug.WriteLine($"{logTag}{HollyDiagnostics.DMAWriteTo}{dst:X}{HollyDiagnostics.SourceLabel}{src:X}{HollyDiagnostics.Space}{len}{HollyDiagnostics.Bytes}");
        _holly.Host.CopyBlockWithoutMmu(dst, src, len);

        if ((lengthReg & HollyBusConstants.DmaLengthControlBit) != 0)
            enableReg = 0;
        else
            enableReg = 1;

        sourceReg += len;
        destinationReg += len;
        startReg = 0;
        lengthReg = 0;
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
                uint len = _holly.SB_ADLEN & HollyBusConstants.DmaLengthMask;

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

                if (!CheckStarOverrun(src) || !CheckStarOverrun(src + len - 1))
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
                    Debug.WriteLine($"{HollyDiagnostics.AICADMASBADDIR1DMAReadTo0x}{dst:X}{HollyDiagnostics.From0x}{src:X}{HollyDiagnostics.Space}{_holly.SB_ADLEN:x}{HollyDiagnostics.Bytes}");
                }
                else
                {
                    Debug.WriteLine($"{HollyDiagnostics.AICADMASBADDIR0DMAWriteTo0x}{dst:X}{HollyDiagnostics.From0x}{src:X}{HollyDiagnostics.Space}{_holly.SB_ADLEN:x}{HollyDiagnostics.Bytes}");
                }

                _holly.Host.CopyBlockWithoutMmu(dst, src, len);
                _holly.SB_ADST = 1;
                _holly.SB_ADSUSP &= ~HollyBusConstants.SuspendStatusBitUnsigned;

                int cycles = unchecked((int)(len * (_holly.Host.Frequency / 2 / G2BusClock)));
                if (cycles <= 512)
                    DmaEndScheduled(0, 0, 0, 0);
                else
                    _holly.Host.Request(_schedulerId, cycles);
            }
        }
    }

    private uint ReadSbAdst(uint address)
    {
        if ((_holly.SB_ISTNRM & (1u << (byte)SpuDma)) != 0 && (_holly.SB_ADST & 2) == 0)
        {
            _holly.SB_ADST |= 2;
            return 1;
        }
        else
        {
            _holly.SB_ADST &= ~2u;
            return _holly.SB_ADST;
        }
    }

}
