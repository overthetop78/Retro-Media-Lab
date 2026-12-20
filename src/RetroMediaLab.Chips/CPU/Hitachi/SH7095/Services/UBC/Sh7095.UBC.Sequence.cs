using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _ubcSequenceMatched, _ubcPending;
    private byte _ubcAfterInstruction;
    private bool _ubcEnabled;
    private bool UbcEnabled { [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] get => _ubcEnabled; }
    private void RefreshUbcEnabled() => _ubcEnabled = (ReadUbc16(Sh7095Constants.UbBbrA) & 0xc0) != 0
        || (ReadUbc16(Sh7095Constants.UbBrcr) & Sh7095Constants.UbcUmd) != 0 && (ReadUbc16(Sh7095Constants.UbBbrB) & 0xc0) != 0;

    private void ObserveUbcCycle(uint address, uint data, int size, bool write,
        bool peripheral = false, bool instruction = false, bool external = false)
    {
        if (!UbcEnabled) return;
        bool wasPending = _ubcPending;
        ushort control = ReadUbc16(Sh7095Constants.UbBrcr);
        bool nativeMode = (control & Sh7095Constants.UbcUmd) != 0;
        if (external && (!nativeMode || (control & Sh7095Constants.UbcEbbe) == 0)) return;
        bool sequence = nativeMode && (control & Sh7095Constants.UbcSeq) != 0;
        bool previousA = _ubcSequenceMatched;
        for (int channel = 0; channel < 2; channel++)
        {
            if (!nativeMode && channel != 0) break;
            int bar = channel == 0 ? Sh7095Constants.UbBarA : Sh7095Constants.UbBarB;
            int bamr = channel == 0 ? Sh7095Constants.UbBamrA : Sh7095Constants.UbBamrB;
            ushort bus = ReadUbc16(channel == 0 ? Sh7095Constants.UbBbrA : Sh7095Constants.UbBbrB);
            if (!MatchBreakCycle(external ? (ushort)(bus & ~3) : bus, peripheral, instruction, write, size)) continue;
            bool match = external
                ? MatchExternalBreakAddress(address, Io32(bar), Io32(bamr))
                : MatchBreakAddress(address, Io32(bar), Io32(bamr), nativeMode && !instruction ? size : 1);
            if (!match) continue;
            if (channel == 1 && !instruction && (control & Sh7095Constants.UbcDbeb) != 0
                && !MatchBreakData(data, Io32(Sh7095Constants.UbBdrB), Io32(Sh7095Constants.UbBdmrB), size)) continue;
            if (sequence && channel == 1 && !previousA) continue;
            if (nativeMode)
            {
                ushort flag = (ushort)(channel == 0 ? (peripheral ? Sh7095Constants.UbcCmfpa : Sh7095Constants.UbcCmfca)
                    : (peripheral ? Sh7095Constants.UbcCmfpb : Sh7095Constants.UbcCmfcb));
                SetUbc16Raw(Sh7095Constants.UbBrcr, (ushort)(ReadUbc16(Sh7095Constants.UbBrcr) | flag));
            }
            if (sequence && channel == 0) { _ubcSequenceMatched = true; continue; }
            if (sequence) _ubcSequenceMatched = false;
            int after = channel == 0 ? Sh7095Constants.UbcPcba : Sh7095Constants.UbcPcbb;
            if (nativeMode && instruction && (control & after) != 0)
                _ubcAfterInstruction |= (byte)(1 << channel);
            else _ubcPending = true;
        }
        if (_ubcPending != wasPending) UpdateInterrupt();
    }

    /// <summary>Report an actual external-master cycle, never a speculative CPU fetch.</summary>
    public void ObserveExternalBusCycle(uint address, uint data, bool write)
        => ObserveUbcCycle(address & Sh7095Constants.PhysicalAddressMask, data, 1, write, true, external: true);
}
