using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _ubcSequenceMatched, _ubcPending;
    private byte _ubcAfterInstruction;
    private bool _ubcEnabled;
    private bool UbcEnabled { [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] get => _ubcEnabled; }
    private void RefreshUbcEnabled() => _ubcEnabled = (ReadUbc16(C.UbBbrA) & 0xc0) != 0
        || (ReadUbc16(C.UbBrcr) & C.UbcUmd) != 0 && (ReadUbc16(C.UbBbrB) & 0xc0) != 0;

    private void ObserveUbcCycle(uint address, uint data, int size, bool write,
        bool peripheral = false, bool instruction = false, bool external = false)
    {
        if (!UbcEnabled) return;
        bool wasPending = _ubcPending;
        ushort control = ReadUbc16(C.UbBrcr);
        bool nativeMode = (control & C.UbcUmd) != 0;
        if (external && (!nativeMode || (control & C.UbcEbbe) == 0)) return;
        bool sequence = nativeMode && (control & C.UbcSeq) != 0;
        bool previousA = _ubcSequenceMatched;
        for (int channel = 0; channel < 2; channel++)
        {
            if (!nativeMode && channel != 0) break;
            int bar = channel == 0 ? C.UbBarA : C.UbBarB;
            int bamr = channel == 0 ? C.UbBamrA : C.UbBamrB;
            ushort bus = ReadUbc16(channel == 0 ? C.UbBbrA : C.UbBbrB);
            if (!MatchBreakCycle(external ? (ushort)(bus & ~3) : bus, peripheral, instruction, write, size)) continue;
            bool match = external
                ? MatchExternalBreakAddress(address, Io32(bar), Io32(bamr))
                : MatchBreakAddress(address, Io32(bar), Io32(bamr), nativeMode && !instruction ? size : 1);
            if (!match) continue;
            if (channel == 1 && !instruction && (control & C.UbcDbeb) != 0
                && !MatchBreakData(data, Io32(C.UbBdrB), Io32(C.UbBdmrB), size)) continue;
            if (sequence && channel == 1 && !previousA) continue;
            if (nativeMode)
            {
                ushort flag = (ushort)(channel == 0 ? (peripheral ? C.UbcCmfpa : C.UbcCmfca)
                    : (peripheral ? C.UbcCmfpb : C.UbcCmfcb));
                SetUbc16Raw(C.UbBrcr, (ushort)(ReadUbc16(C.UbBrcr) | flag));
            }
            if (sequence && channel == 0) { _ubcSequenceMatched = true; continue; }
            if (sequence) _ubcSequenceMatched = false;
            int after = channel == 0 ? C.UbcPcba : C.UbcPcbb;
            if (nativeMode && instruction && (control & after) != 0)
                _ubcAfterInstruction |= (byte)(1 << channel);
            else _ubcPending = true;
        }
        if (_ubcPending != wasPending) UpdateInterrupt();
    }

    /// <summary>Report an actual external-master cycle, never a speculative CPU fetch.</summary>
    public void ObserveExternalBusCycle(uint address, uint data, bool write)
        => ObserveUbcCycle(address & C.PhysicalAddressMask, data, 1, write, true, external: true);
}
