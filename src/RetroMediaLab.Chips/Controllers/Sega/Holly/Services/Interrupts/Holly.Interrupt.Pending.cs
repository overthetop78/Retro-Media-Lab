using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    private uint _pendingGeneration;

    internal void InvalidatePending() => _pendingGeneration = unchecked(_pendingGeneration + 1);

    private void UpdatePending()
    {
        InvalidatePending();
        uint generation = _pendingGeneration;
        uint normal = _holly.SB_ISTNRM | _holly.SB_ISTNRM1;
        uint error = _holly.SB_ISTERR;
        uint external = _holly.SB_ISTEXT;

        _holly.Host.SetPending(HollyInterruptLevel.Level2,
            ((normal & _holly.SB_IML2NRM) | (error & _holly.SB_IML2ERR) | (external & _holly.SB_IML2EXT)) != 0);
        if (generation != _pendingGeneration)
        {
            Rl4Pending();
            Rl6Pending();
            return;
        }

        _holly.Host.SetPending(HollyInterruptLevel.Level4,
            ((normal & _holly.SB_IML4NRM) | (error & _holly.SB_IML4ERR) | (external & _holly.SB_IML4EXT)) != 0);
        if (generation != _pendingGeneration)
        {
            Rl6Pending();
            return;
        }

        _holly.Host.SetPending(HollyInterruptLevel.Level6,
            ((normal & _holly.SB_IML6NRM) | (error & _holly.SB_IML6ERR) | (external & _holly.SB_IML6EXT)) != 0);
    }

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
