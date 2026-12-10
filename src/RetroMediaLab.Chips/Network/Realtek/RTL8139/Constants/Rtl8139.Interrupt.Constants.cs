namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int PCIErr = 0x8000;
    private const int PCSTimeout = 0x4000;
    private const int RxFIFOOver = 0x40;
    private const int RxUnderrun = 0x20;
    private const int RxOverflow = 0x10;
    private const int TxErr = 0x08;
    private const int TxOK = 0x04;
    private const int RxErr = 0x02;
    private const int RxOK = 0x01;
    private const int RxAckBits = RxFIFOOver | RxOverflow | RxOK;
}
