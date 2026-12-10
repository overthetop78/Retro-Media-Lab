namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int TxHostOwns = 0x2000;
    private const int TxUnderrun = 0x4000;
    private const int TxStatOK = 0x8000;
    private const int TxOutOfWindow = 0x20000000;
    private const int TxAborted = 0x40000000;
    private const uint TxCarrierLost = 0x80000000;
    private const int TxIFGShift = 24;
    private const int TxIFG84 = (0 << TxIFGShift);
    private const int TxIFG88 = (1 << TxIFGShift);
    private const int TxIFG92 = (2 << TxIFGShift);
    private const int TxIFG96 = (3 << TxIFGShift);
    private const int TxLoopBack = (1 << 18) | (1 << 17);
    private const int TxCRC = (1 << 16);
    private const int TxClearAbt = (1 << 0);
    private const int TxDMAShift = 8;
    private const int TxRetryShift = 4;
    private const int TxVersionMask = 0x7C800000;
    private const int TSAD_TOK3 = 1<<15;
    private const int TSAD_TOK2 = 1<<14;
    private const int TSAD_TOK1 = 1<<13;
    private const int TSAD_TOK0 = 1<<12;
    private const int TSAD_TUN3 = 1<<11;
    private const int TSAD_TUN2 = 1<<10;
    private const int TSAD_TUN1 = 1<<9;
    private const int TSAD_TUN0 = 1<<8;
    private const int TSAD_TABT3 = 1<<7;
    private const int TSAD_TABT2 = 1<<6;
    private const int TSAD_TABT1 = 1<<5;
    private const int TSAD_TABT0 = 1<<4;
    private const int TSAD_OWN3 = 1<<3;
    private const int TSAD_OWN2 = 1<<2;
    private const int TSAD_OWN1 = 1<<1;
    private const int TSAD_OWN0 = 1<<00;
}
