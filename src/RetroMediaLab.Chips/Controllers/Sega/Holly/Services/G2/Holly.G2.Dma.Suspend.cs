using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    internal uint ReadSuspend(uint address)
    {
        address = SB_BASE + ((address - SB_BASE) & HollyBusConstants.RegisterAddressMask);
        return (_holly.Register32(address - SuspendTriggerOffset) & SuspendEnableBit) != 0
            ? _holly.Register32(address) & SuspendReadMask : 0;
    }

    internal void WriteSuspend(uint address, uint data)
    {
        address = SB_BASE + ((address - SB_BASE) & HollyBusConstants.RegisterAddressMask);
        ref uint status = ref _holly.Register32(address);
        uint oldRequest = status & 1;
        if ((_holly.Register32(address - SuspendTriggerOffset) & SuspendEnableBit) == 0)
        {
            status &= ~1u;
            return;
        }
        status = (status & ~1u) | (data & 1);
        if ((data & 1) != 0)
        {
            status |= HollyBusConstants.SuspendStatusBitUnsigned;
            return;
        }
        if (oldRequest == 0) return;
        uint start = address - sizeof(uint);
        if ((_holly.Register32(start) & 1) == 0) return;
        uint debug = DebugAddress(start);
        uint source = start - SB_ADST_addr + SB_ADSTAR_addr;
        if (_holly.Register32(debug + RootCounterOffset) != _holly.Register32(source)) return;
        _holly.Register32(start) = 0;
        switch (start)
        {
            case SB_ADST_addr: WriteSbAdst(start, 1); break;
            case SB_E1ST_addr:
                WriteDmaStart(start, 1, SB_E1EN_addr, start, SB_E1STAR_addr, SB_E1STAG_addr,
                    SB_E1LEN_addr, SB_E1DIR_addr, ExtDma1, Ext1InvalidAddress, Ext1Overrun, Ext1Tag);
                break;
            case SB_E2ST_addr:
                WriteDmaStart(start, 1, SB_E2EN_addr, start, SB_E2STAR_addr, SB_E2STAG_addr,
                    SB_E2LEN_addr, SB_E2DIR_addr, ExtDma2, Ext2InvalidAddress, Ext2Overrun, Ext2Tag);
                break;
            case SB_DDST_addr:
                WriteDmaStart(start, 1, SB_DDEN_addr, start, SB_DDSTAR_addr, SB_DDSTAG_addr,
                    SB_DDLEN_addr, SB_DDDIR_addr, DevDma, DevInvalidAddress, DevOverrun, DdevTag);
                break;
        }
    }

    private static uint DebugAddress(uint start) =>
        SB_ADSTAGD_addr + (start - SB_ADST_addr) / ParameterStride * DebugStride;

    private bool PrepareBlock(uint start, uint source, uint destination, uint control)
    {
        uint debug = DebugAddress(start);
        _holly.Register32(debug) = destination;
        _holly.Register32(debug + RootCounterOffset) = source;
        _holly.Register32(debug + LengthCounterOffset) = control & TransferLengthMask;
        uint suspend = start + sizeof(uint);
        uint trigger = start - SB_ADST_addr + SB_ADTSEL_addr;
        if ((_holly.Register32(trigger) & SuspendEnableBit) != 0
            && (_holly.Register32(suspend) & 1) != 0)
        {
            _holly.Register32(suspend) |= HollyBusConstants.SuspendStatusBitUnsigned;
            return false;
        }
        _holly.Register32(suspend) &= ~HollyBusConstants.SuspendStatusBitUnsigned;
        return true;
    }
}
