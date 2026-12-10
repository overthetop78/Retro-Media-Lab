namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteBasicModeStatus(Rtl8139State state, uint value)
    {
        value &= 0xffff;
        Log($"BasicModeStatus register write(w) val=0x{value:x4}");
        state.BasicModeStatus = (ushort)SetMasked(value, 0xff3f, state.BasicModeStatus);
    }

    private static uint ReadBasicModeStatus(Rtl8139State state)
    {
        uint result = state.BasicModeStatus;
        Log($"BasicModeStatus register read(w) val=0x{result:x4}");
        return result;
    }

    private static ushort ReadCscr(Rtl8139State state)
    {
        Log($"CSCR read val=0x{state.Cscr:x4}");
        return state.Cscr;
    }
}
