using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    private void WriteSbIML6NRM(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML6NRM = data;
        Rl6Pending();
    }

    private void WriteSbIML4NRM(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML4NRM = data;
        Rl4Pending();
    }

    private void WriteSbIML2NRM(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML2NRM = data;
        Rl2Pending();
    }

    private void WriteSbIML6EXT(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML6EXT = data;
        Rl6Pending();
    }

    private void WriteSbIML4EXT(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML4EXT = data;
        Rl4Pending();
    }

    private void WriteSbIML2EXT(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML2EXT = data;
        Rl2Pending();
    }

    private void WriteSbIML6ERR(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML6ERR = data;
        Rl6Pending();
    }

    private void WriteSbIML4ERR(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML4ERR = data;
        Rl4Pending();
    }

    private void WriteSbIML2ERR(uint address, uint data, bool naomi2)
    {
        if (naomi2 && (address & HollyBusConstants.SecondaryBusAddressBit) != 0)
            return;

        _holly.SB_IML2ERR = data;
        Rl2Pending();
    }

}
