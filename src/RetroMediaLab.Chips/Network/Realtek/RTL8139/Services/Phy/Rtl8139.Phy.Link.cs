namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static int ScheduledLinkChange(Rtl8139State state)
    {
        state.IntrStatus |= RxUnderrun;
        UpdateIrq(state);
        return 0;
    }
}
