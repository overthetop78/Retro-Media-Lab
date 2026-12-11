using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyInterruptController
{
    private readonly Holly _holly;

    internal HollyInterruptController(Holly holly) => _holly = holly;

    internal void Init()
    {
    }

    internal void Term()
    {
    }

    internal void Reset(bool hard)
    {
        InvalidatePending();
        if (hard)
        {
            _holly.Registers.SetWriteHandler<uint>(SB_ISTEXT_addr, WriteSbIstext);
            _holly.Registers.SetWriteHandler<uint>(SB_ISTERR_addr, WriteSbIsterr);

            if (_holly.Host.HasSecondaryInterruptBank)
            {
                _holly.Registers.SetHandlers(SB_ISTNRM_addr, address => ReadSbIstnrm(address, true),
                    (address, data) => WriteSbIstnrm(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6NRM_addr, (address, data) => WriteSbIML6NRM(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4NRM_addr, (address, data) => WriteSbIML4NRM(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2NRM_addr, (address, data) => WriteSbIML2NRM(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6EXT_addr, (address, data) => WriteSbIML6EXT(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4EXT_addr, (address, data) => WriteSbIML4EXT(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2EXT_addr, (address, data) => WriteSbIML2EXT(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6ERR_addr, (address, data) => WriteSbIML6ERR(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4ERR_addr, (address, data) => WriteSbIML4ERR(address, data, true));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2ERR_addr, (address, data) => WriteSbIML2ERR(address, data, true));
            }
            else
            {
                _holly.Registers.SetHandlers(SB_ISTNRM_addr, address => ReadSbIstnrm(address, false),
                    (address, data) => WriteSbIstnrm(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6NRM_addr, (address, data) => WriteSbIML6NRM(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4NRM_addr, (address, data) => WriteSbIML4NRM(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2NRM_addr, (address, data) => WriteSbIML2NRM(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6EXT_addr, (address, data) => WriteSbIML6EXT(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4EXT_addr, (address, data) => WriteSbIML4EXT(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2EXT_addr, (address, data) => WriteSbIML2EXT(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML6ERR_addr, (address, data) => WriteSbIML6ERR(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML4ERR_addr, (address, data) => WriteSbIML4ERR(address, data, false));
                _holly.Registers.SetWriteHandler<uint>(SB_IML2ERR_addr, (address, data) => WriteSbIML2ERR(address, data, false));
            }
        }
    }
}
