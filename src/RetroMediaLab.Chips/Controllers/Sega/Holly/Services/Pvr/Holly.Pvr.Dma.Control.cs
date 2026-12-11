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
        _holly.Registers.SetWriteHandler<uint>(SB_PDEN_addr, (_, data) =>
        {
            _holly.SB_PDEN = data & 1;
            if (_holly.SB_PDEN == 0) _holly.SB_PDST = 0;
        });
        _holly.Registers.SetWriteHandler<uint>(SB_C2DST_addr, WriteSbChannel2Start);
        _holly.Registers.SetWriteHandler<uint>(SB_SDST_addr, WriteSbSortDmaStart);
    }

    internal void Term()
    {
        IHollyCpuDma dma = _holly.Host.Dma;
        if (dma.Channel2ScheduleId >= 0)
            _holly.Host.Request(dma.Channel2ScheduleId, -1);
        dma.Channel2StopRequested = false;
        dma.BindChannel2Service(null);
    }

    internal void Reset(bool hard)
    {
        IHollyCpuDma dma = _holly.Host.Dma;
        if (dma.Channel2ScheduleId >= 0)
            _holly.Host.Request(dma.Channel2ScheduleId, -1);
        dma.Channel2StopRequested = false;
        _holly.SB_C2DST = 0;
        _holly.SB_PDST = 0;
        _holly.SB_SDST = 0;
    }
}
