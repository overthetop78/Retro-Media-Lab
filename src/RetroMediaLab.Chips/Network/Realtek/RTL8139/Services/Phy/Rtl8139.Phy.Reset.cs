namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void ResetPhy(Rtl8139State state)
    {
        state.BasicModeStatus = 0x7809;
        state.BasicModeStatus |= 0x0020;
        state.BasicModeStatus |= 0x04;
        state.NWayAdvert = 0x05e1;
        state.NWayLpar = 0x05e1;
        state.NWayExpansion = 0x0001;
        state.Cscr = CSCR_F_LINK_100 | CSCR_HEART_BIT | CSCR_LD;
        state.Bus.RequestEvent(state.SchedulerId, 2000000);
    }
}
