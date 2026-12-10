namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int CmdReset = 0x10;
    private const int CmdRxEnb = 0x08;
    private const int CmdTxEnb = 0x04;
    private const int RxBufEmpty = 0x01;
}
