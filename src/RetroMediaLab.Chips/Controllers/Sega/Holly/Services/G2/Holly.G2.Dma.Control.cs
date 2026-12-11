using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG2Dma
{
    private readonly Holly _holly;

    internal HollyG2Dma(Holly holly) => _holly = holly;

    private int _schedulerId = -1;
    internal int SchedulerId => _schedulerId;

    internal void Init()
    {
        _holly.Registers.SetHandlers(SB_ADST_addr, ReadSbAdst, WriteSbAdst);
        _holly.Registers.SetWriteHandler<uint>(SB_ADEN_addr, (_, data) =>
        {
            _holly.SB_ADEN = data & 1;
            if (_holly.SB_ADEN == 0 && (_holly.SB_ADST & 1) != 0)
            {
                _holly.SB_ADST = 0;
                if (_schedulerId >= 0) _holly.Host.Request(_schedulerId, -1);
            }
        });
        _holly.Registers.SetWriteHandler<uint>(SB_ADSTAR_addr, (a, d) => WriteSbStar(a, d, SB_ADSTAR_addr, AicaInvalidAddress, AicaTag));
        _holly.Registers.SetWriteHandler<uint>(SB_ADSTAG_addr, (a, d) => WriteSbStag(a, d, SB_ADSTAG_addr, AicaInvalidAddress, AicaTag));

        _holly.Registers.SetWriteHandler<uint>(SB_E1ST_addr, (a, d) => WriteDmaStart(a, d, SB_E1EN_addr, SB_E1ST_addr, SB_E1STAR_addr,
            SB_E1STAG_addr, SB_E1LEN_addr, SB_E1DIR_addr, ExtDma1, Ext1InvalidAddress, Ext1Overrun, Ext1Tag));
        _holly.Registers.SetWriteHandler<uint>(SB_E1STAR_addr, (a, d) => WriteSbStar(a, d, SB_E1STAR_addr, Ext1InvalidAddress, Ext1Tag));
        _holly.Registers.SetWriteHandler<uint>(SB_E1STAG_addr, (a, d) => WriteSbStag(a, d, SB_E1STAG_addr, Ext1InvalidAddress, Ext1Tag));

        _holly.Registers.SetWriteHandler<uint>(SB_E2ST_addr, (a, d) => WriteDmaStart(a, d, SB_E2EN_addr, SB_E2ST_addr, SB_E2STAR_addr,
            SB_E2STAG_addr, SB_E2LEN_addr, SB_E2DIR_addr, ExtDma2, Ext2InvalidAddress, Ext2Overrun, Ext2Tag));
        _holly.Registers.SetWriteHandler<uint>(SB_E2STAR_addr, (a, d) => WriteSbStar(a, d, SB_E2STAR_addr, Ext2InvalidAddress, Ext2Tag));
        _holly.Registers.SetWriteHandler<uint>(SB_E2STAG_addr, (a, d) => WriteSbStag(a, d, SB_E2STAG_addr, Ext2InvalidAddress, Ext2Tag));

        _holly.Registers.SetWriteHandler<uint>(SB_DDST_addr, (a, d) => WriteDmaStart(a, d, SB_DDEN_addr, SB_DDST_addr, SB_DDSTAR_addr,
            SB_DDSTAG_addr, SB_DDLEN_addr, SB_DDDIR_addr, DevDma, DevInvalidAddress, DevOverrun, DdevTag));
        _holly.Registers.SetWriteHandler<uint>(SB_DDSTAR_addr, (a, d) => WriteSbStar(a, d, SB_DDSTAR_addr, DevInvalidAddress, DdevTag));
        _holly.Registers.SetWriteHandler<uint>(SB_DDSTAG_addr, (a, d) => WriteSbStag(a, d, SB_DDSTAG_addr, DevInvalidAddress, DdevTag));

        _holly.Registers.SetWriteOnly<uint>(SB_G2APRO_addr, WriteSbG2Apro);
        _schedulerId = _holly.Host.Register(0, DmaEndScheduled);
    }

    internal void Reset(bool hard)
    {
        if (_schedulerId >= 0)
            _holly.Host.Request(_schedulerId, -1);
        _holly.SB_ADST = 0;
        _holly.SB_E1ST = 0;
        _holly.SB_E2ST = 0;
        _holly.SB_DDST = 0;
        if (hard)
        {
            _holly.SB_G2APRO = HollyBusConstants.DefaultProtectionRange;
        }
    }

    internal void Term()
    {
        if (_schedulerId >= 0)
            _holly.Host.Unregister(_schedulerId);
        _schedulerId = -1;
    }

}
