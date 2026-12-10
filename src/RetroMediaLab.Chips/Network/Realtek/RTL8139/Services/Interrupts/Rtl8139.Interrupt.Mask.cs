namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteInterruptMask(Rtl8139State state, uint value)
    {
        Log($"IntrMask write(w) val=0x{value:x4}");
        state.IntrMask = (ushort)SetMasked(value, 0x1e00, state.IntrMask);
        UpdateIrq(state);
    }

    private static uint ReadInterruptMask(Rtl8139State state)
    {
        Log($"IntrMask read(w) val=0x{state.IntrMask:x4}");
        return state.IntrMask;
    }
}
