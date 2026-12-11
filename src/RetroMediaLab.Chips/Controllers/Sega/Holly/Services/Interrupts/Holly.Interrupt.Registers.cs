using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    private uint ReadSbIstnrm(uint address, bool naomi2)
    {
        uint result = (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0 ? _holly.SB_ISTNRM1 : _holly.SB_ISTNRM) & HollyBusConstants.NormalInterruptStatusMask;
        if (_holly.SB_ISTEXT != 0)
            result |= HollyBusConstants.ExternalInterruptStatusBit;

        if (_holly.SB_ISTERR != 0)
            result |= HollyBusConstants.DmaLengthControlBit;

        return result;
    }

    private void WriteSbIstnrm(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            _holly.SB_ISTNRM1 &= ~data;
        else
            _holly.SB_ISTNRM &= ~data;
        Rl2Pending();
        Rl4Pending();
        Rl6Pending();
    }

    private void WriteSbIstext(uint address, uint data)
    {
    }

    private void WriteSbIsterr(uint address, uint data)
    {
        _holly.SB_ISTERR &= ~data;
        Rl2Pending();
        Rl4Pending();
        Rl6Pending();
    }

}
