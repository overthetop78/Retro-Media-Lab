namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteBasicModeControl(Rtl8139State state, uint value)
    {
        value &= 0xffff;
        Log($"BasicModeCtrl register write(w) val=0x{value:x4}");
        uint mask = 0xccff | 0x3000 | 0x0100;
        if ((value & 0x8000) != 0)
            ResetPhy(state);
        state.BasicModeCtrl = (ushort)SetMasked(value, mask, state.BasicModeCtrl);
    }

    private static uint ReadBasicModeControl(Rtl8139State state)
    {
        uint result = state.BasicModeCtrl;
        Log($"BasicModeCtrl register read(w) val=0x{result:x4}");
        return result;
    }
}
