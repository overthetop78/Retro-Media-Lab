namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void UpdateIrq(Rtl8139State state)
    {
        int level = (state.IntrStatus & state.IntrMask) != 0 ? 1 : 0;
        Log($"Set IRQ to {level} ({state.IntrStatus:x4} {state.IntrMask:x4})");
        state.Bus.SetInterrupt(level);
    }
}
