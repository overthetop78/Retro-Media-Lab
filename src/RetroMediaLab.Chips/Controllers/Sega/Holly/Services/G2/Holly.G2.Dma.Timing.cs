using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private int DmaEndScheduled(int tag, int cycles, int jitter, nint argument)
    {
        uint length = _holly.SB_ADLEN & HollyBusConstants.DmaLengthMask;
        if ((_holly.SB_ADLEN & HollyBusConstants.DmaLengthControlBit) != 0)
            _holly.SB_ADEN = 0;
        else
            _holly.SB_ADEN = 1;

        _holly.SB_ADSTAR += length;
        _holly.SB_ADSTAG += length;
        _holly.SB_ADST = 0;
        _holly.SB_ADLEN = 0;
        _holly.SB_ADSUSP |= HollyBusConstants.SuspendStatusBit;
        _holly.Interrupts.RaiseInterrupt(SpuDma);
        return 0;
    }

}
