using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    internal void RaiseInterrupt(HollyInterruptId interrupt)
    {
        byte type = unchecked((byte)((uint)interrupt >> 8));
        uint mask = 1u << unchecked((byte)interrupt);
        switch (type)
        {
            case 0:
                _holly.SB_ISTNRM |= mask;
                break;
            case 1:
                _holly.SB_ISTEXT |= mask;
                break;
            case 2:
                _holly.SB_ISTERR |= mask;
                break;
        }
        UpdatePending();
        if ((_holly.SB_PDEN & _holly.SB_PDTSEL & 1) != 0)
            _holly.PvrDma.InterruptRaised(type, mask);
    }

    internal void RaiseInterruptBothClx(HollyInterruptId interrupt)
    {
        byte type = unchecked((byte)((uint)interrupt >> 8));
        uint mask = 1u << unchecked((byte)interrupt);
        switch (type)
        {
            case 0:
                _holly.SB_ISTNRM1 |= mask;
                _holly.SB_ISTNRM |= mask;
                break;
            case 1:
                _holly.SB_ISTEXT |= mask;
                break;
            case 2:
                _holly.SB_ISTERR |= mask;
                break;
        }
        UpdatePending();
        if ((_holly.SB_PDEN & _holly.SB_PDTSEL & 1) != 0)
            _holly.PvrDma.InterruptRaised(type, mask);
    }

}
