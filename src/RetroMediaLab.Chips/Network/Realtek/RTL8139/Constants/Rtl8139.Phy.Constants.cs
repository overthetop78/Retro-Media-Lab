namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int CSCR_Testfun = 1<<15;
    private const int CSCR_LD = 1<<9;
    private const int CSCR_HEART_BIT = 1<<8;
    private const int CSCR_JBEN = 1<<7;
    private const int CSCR_F_LINK_100 = 1<<6;
    private const int CSCR_F_Connect = 1<<5;
    private const int CSCR_Con_status = 1<<3;
    private const int CSCR_Con_status_En = 1<<2;
    private const int CSCR_PASS_SCR = 1<<0;
}
