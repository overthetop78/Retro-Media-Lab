using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyPvrDma
{
    private readonly Holly _holly;

    internal HollyPvrDma(Holly holly) => _holly = holly;

    internal void Init()
    {
        BurstWriteCycles = (int)_holly.CyclesForTransfer(BurstBytes, 640_000_000);
        _holly.Host.Dma.BindChannel2Service(RunChannel2);
        _holly.Registers.SetWriteHandler<uint>(SB_PDST_addr, WriteSbPvrDmaStart);
        _holly.Registers.SetWriteHandler<uint>(SB_C2DST_addr, WriteSbChannel2Start);
        _holly.Registers.SetWriteHandler<uint>(SB_SDST_addr, WriteSbSortDmaStart);
    }

    internal void Term()
    {
        _holly.Host.Dma.BindChannel2Service(null);
    }

    internal void Reset(bool hard)
    {
    }
}
