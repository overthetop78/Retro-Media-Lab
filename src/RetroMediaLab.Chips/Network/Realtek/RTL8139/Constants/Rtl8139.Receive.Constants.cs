namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int RxMulticast = 0x8000;
    private const int RxPhysical = 0x4000;
    private const int RxBroadcast = 0x2000;
    private const int RxBadSymbol = 0x0020;
    private const int RxRunt = 0x0010;
    private const int RxTooLong = 0x0008;
    private const int RxCRCErr = 0x0004;
    private const int RxBadAlign = 0x0002;
    private const int RxStatusOK = 0x0001;
    private const int AcceptErr = 0x20;
    private const int AcceptRunt = 0x10;
    private const int AcceptBroadcast = 0x08;
    private const int AcceptMulticast = 0x04;
    private const int AcceptMyPhys = 0x02;
    private const int AcceptAllPhys = 0x01;
    private const int RxCfgFIFOShift = 13;
    private const int RxCfgFIFONone = (7 << RxCfgFIFOShift);
    private const int RxCfgDMAShift = 8;
    private const int RxCfgDMAUnlimited = (7 << RxCfgDMAShift);
    private const int RxCfgRcv8K = 0;
    private const int RxCfgRcv16K = (1 << 11);
    private const int RxCfgRcv32K = (1 << 12);
    private const int RxCfgRcv64K = (1 << 11) | (1 << 12);
    private const int RxNoWrap = (1 << 7);
}
