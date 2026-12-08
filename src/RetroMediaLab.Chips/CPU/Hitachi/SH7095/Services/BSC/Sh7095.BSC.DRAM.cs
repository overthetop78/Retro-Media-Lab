using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private uint _dramRow;
    private ulong _dramReady;
    private bool _dramOpen;

    private void StartDramAccess()
    {
        ref var t = ref _busTransaction;
        // Static-column pseudo-SRAM keeps CE during the controller's current burst operand.
        uint row = t.Memory == Sh7095BscMemory.Dram
            ? CurrentPhysicalAddress >> (DramColumnBits(t.Mcr) + 1) & 0x1fff
            : CurrentPhysicalAddress >> 4;
        if (_dramReady > Ticks)
        { t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = _dramReady; return; }
        bool page = (t.Mcr & 0x400) != 0;
        if (_dramOpen && page && _dramRow == row) { StartPhysicalBeat(); return; }
        if (_dramOpen)
        {
            _dramOpen = false; _dramReady = Ticks + (uint)MemoryPrechargeClocks(t.Mcr);
            t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = _dramReady; return;
        }
        if (!StartDackAddress()) return;
        _dramRow = row; _dramOpen = true;
        t.Phase = Sh7095BscPhase.Activating; t.NextEvent = Ticks + (uint)MemoryActivateClocks(t.Mcr);
    }

    private void CompleteDramBeat(bool more)
    {
        ref var t = ref _busTransaction;
        bool keep = (t.Mcr & 0x400) != 0 && (more || t.Memory == Sh7095BscMemory.Dram && (t.Mcr & 0x200) != 0);
        if (keep) return;
        _dramOpen = false;
        // The next Tp overlaps this beat's Tc2 (figures 7.31 and 7.38).
        _dramReady = Ticks + (uint)(MemoryPrechargeClocks(t.Mcr) - 1);
    }

    private static int DramColumnBits(ushort mcr)
    {
        if ((mcr & 0x80) != 0) throw new InvalidOperationException("Reserved DRAM address multiplex configuration.");
        return 8 + (mcr >> 4 & 3);
    }

    private static int DramCasClocks(ushort wcr)
    {
        int code = wcr >> 6 & 3;
        if (code == 3) throw new InvalidOperationException("Reserved DRAM CAS specification.");
        return code + 1;
    }

    private static int MemoryPrechargeClocks(ushort mcr) => 1 + (mcr >> 15 & 1);
    private static int MemoryActivateClocks(ushort mcr) => 1 + (mcr >> 14 & 1);
    private static int MemoryRefreshHoldClocks(ushort mcr)
    {
        int code = mcr >> 11 & 3;
        if (code == 3) throw new InvalidOperationException("Reserved refresh RAS hold specification.");
        return code + 2;
    }
}
