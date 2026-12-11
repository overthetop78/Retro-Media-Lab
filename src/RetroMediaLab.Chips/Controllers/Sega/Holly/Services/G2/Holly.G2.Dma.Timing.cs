using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private static uint TransferLength(uint control)
    {
        uint length = control & TransferLengthMask;
        return length == 0 ? MaximumDmaLength : length;
    }

    private int DmaEndScheduled(int tag, int cycles, int jitter, nint argument)
    {
        if ((_holly.SB_ADST & 1) == 0) return 0;
        uint length = _holly.SB_ADLEN & TransferLengthMask;
        if (length == 0) length = MaximumDmaLength;
        if ((_holly.SB_ADLEN & HollyBusConstants.DmaLengthControlBit) != 0)
            _holly.SB_ADEN = 0;
        else
            _holly.SB_ADEN = 1;

        _holly.SB_ADSTARD = (_holly.SB_ADSTAR + length) & HollyBusConstants.PhysicalBurstAddressMask;
        _holly.SB_ADSTAGD = (_holly.SB_ADSTAG + length) & HollyBusConstants.PhysicalBurstAddressMask;
        _holly.SB_ADLEND = _holly.SB_ADLEN & TransferLengthMask;
        _holly.SB_ADST = 0;
        _holly.SB_ADSUSP |= HollyBusConstants.SuspendStatusBit;
        _holly.Interrupts.RaiseInterrupt(SpuDma);
        return 0;
    }

}
