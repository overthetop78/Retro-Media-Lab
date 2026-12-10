namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteInterruptStatus(Rtl8139State state, uint value)
    {
        Log($"IntrStatus write(w) val=0x{value:x4}");
        ushort status = (ushort)(state.IntrStatus & ~value);
        status = (ushort)SetMasked(status, 0x1e00, state.IntrStatus);
        state.IntrStatus = 0;
        UpdateIrq(state);
        state.IntrStatus = status;
        SetNextTimer(state);
        UpdateIrq(state);
    }

    private static uint ReadInterruptStatus(Rtl8139State state)
    {
        Log($"IntrStatus read(w) val=0x{state.IntrStatus:x4}");
        return state.IntrStatus;
    }

    private static void WriteMultiInterrupt(Rtl8139State state, uint value)
    {
        Log($"MultiIntr write(w) val=0x{value:x4}");
        state.MultiIntr = (ushort)SetMasked(value, 0xf000, state.MultiIntr);
    }

    private static uint ReadMultiInterrupt(Rtl8139State state)
    {
        Log($"MultiIntr read(w) val=0x{state.MultiIntr:x4}");
        return state.MultiIntr;
    }
}
