namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int Cfg1_PM_Enable = 0x01;
    private const int Cfg1_VPD_Enable = 0x02;
    private const int Cfg1_PIO = 0x04;
    private const int Cfg1_MMIO = 0x08;
    private const int LWAKE = 0x10;
    private const int Cfg1_Driver_Load = 0x20;
    private const int Cfg1_LED0 = 0x40;
    private const int Cfg1_LED1 = 0x80;
    private const int SLEEP = (1 << 1);
    private const int PWRDN = (1 << 0);
    private const int Cfg3_FBtBEn = (1 << 0);
    private const int Cfg3_FuncRegEn = (1 << 1);
    private const int Cfg3_CLKRUN_En = (1 << 2);
    private const int Cfg3_CardB_En = (1 << 3);
    private const int Cfg3_LinkUp = (1 << 4);
    private const int Cfg3_Magic = (1 << 5);
    private const int Cfg3_PARM_En = (1 << 6);
    private const int Cfg3_GNTSel = (1 << 7);
    private const int LWPTN = (1 << 2);
    private const int Cfg5_PME_STS = (1 << 0);
    private const int Cfg5_LANWake = (1 << 1);
    private const int Cfg5_LDPS = (1 << 2);
    private const int Cfg5_FIFOAddrPtr = (1 << 3);
    private const int Cfg5_UWF = (1 << 4);
    private const int Cfg5_MWF = (1 << 5);
    private const int Cfg5_BWF = (1 << 6);
}
