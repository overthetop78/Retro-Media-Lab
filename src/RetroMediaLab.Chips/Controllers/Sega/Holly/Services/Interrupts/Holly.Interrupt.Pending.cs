using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    private void Rl6Pending()
    {
        bool normal = (_holly.SB_ISTNRM & _holly.SB_IML6NRM) != 0;
        bool error = (_holly.SB_ISTERR & _holly.SB_IML6ERR) != 0;
        bool external = (_holly.SB_ISTEXT & _holly.SB_IML6EXT) != 0;
        bool secondaryNormal = (_holly.SB_ISTNRM1 & _holly.SB_IML6NRM) != 0;

        _holly.Host.SetPending(HollyInterruptLevel.Level6, normal || error || external || secondaryNormal);
    }

    private void Rl4Pending()
    {
        bool normal = (_holly.SB_ISTNRM & _holly.SB_IML4NRM) != 0;
        bool error = (_holly.SB_ISTERR & _holly.SB_IML4ERR) != 0;
        bool external = (_holly.SB_ISTEXT & _holly.SB_IML4EXT) != 0;
        bool secondaryNormal = (_holly.SB_ISTNRM1 & _holly.SB_IML4NRM) != 0;

        _holly.Host.SetPending(HollyInterruptLevel.Level4, normal || error || external || secondaryNormal);
    }

    private void Rl2Pending()
    {
        bool normal = (_holly.SB_ISTNRM & _holly.SB_IML2NRM) != 0;
        bool error = (_holly.SB_ISTERR & _holly.SB_IML2ERR) != 0;
        bool external = (_holly.SB_ISTEXT & _holly.SB_IML2EXT) != 0;
        bool secondaryNormal = (_holly.SB_ISTNRM1 & _holly.SB_IML2NRM) != 0;

        _holly.Host.SetPending(HollyInterruptLevel.Level2, normal || error || external || secondaryNormal);
    }

}
