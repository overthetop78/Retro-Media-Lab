using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyMapleDma
{
    internal void VBlank()
    {
        if ((_holly.SB_MDEN & 1) != 0)
        {
            if (_holly.SB_MDTSEL == 1)
            {
                if (DdtPendingReset)
                {
#if HOLLY_DMA_TRACE
                    Debug.WriteLine(HollyDiagnostics.DDTVblankResetPending);
#endif
                }
                else
                {
                    _holly.SB_MDST = 1;
                    DoDma();
                    if (((_holly.SB_MSYS >> 12) & 1) != 0)
                        DdtPendingReset = true;
                }
            }
            else
            {
                DdtPendingReset = false;
                if (SdckbOccupied)
                    Schedule(0, 0, 0, 0);
            }
            SdckbOccupied = false;
        }
    }

    private int Schedule(int tag, int cycles, int jitter, nint argument)
    {
        if ((_holly.SB_MDEN & 1) != 0 && ((_holly.SB_MDST & 1) != 0 || SdckbOccupied))
        {
            foreach (var (address, start, count) in DmaOut)
            {
                if (address == 0)
                {
                    AbortDma(MapleOverrun);
                    return 0;
                }
                if (count == 0)
                    continue;
                uint size = (uint)count * sizeof(uint);
                if ((address >> 26) != 3 || size > HollyBusConstants.DmaRamAreaEndUnsigned - address
                    || !CheckMdapro(address) || !CheckMdapro(address + size - 1)
                    || _holly.Host.GetMemoryPointer(address, 1) == null
                    || _holly.Host.GetMemoryPointer(address + size - 1, 1) == null)
                {
                    AbortDma(MapleOverrun);
                    return 0;
                }
                ReadOnlySpan<uint> payload = GetDmaReply(start, count);
                fixed (uint* data = payload)
                    _holly.Host.WriteBlockWithoutMmu(address, data, size);
            }
            _holly.SB_MDST = 0;
            _holly.Interrupts.RaiseInterrupt(MapleDma);
        }
        else
        {
            Trace.TraceInformation(HollyDiagnostics.WARNINGMAPLEDMAABORT);
            _holly.SB_MDST = 0;
        }
        ClearDmaReplies();
        return 0;
    }

}
