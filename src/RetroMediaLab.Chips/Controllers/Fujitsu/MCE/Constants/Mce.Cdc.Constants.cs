namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const byte CdcMainHostAccess = 0x42;
    private const byte CdcSubHostAccess = 0x43;
    private const byte CdcHostAccessMask = 0x47;
    private const byte CdcTransferCompleteBit = 0x80;
    private const byte CdcDataReadyBit = 0x40;
    private const byte CdcDataReadyClear = 0xbf;
    private const byte CdcDestinationMask = 7;
}
