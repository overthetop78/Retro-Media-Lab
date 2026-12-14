namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{
    private const uint RfidReplyByteMask = byte.MaxValue;
    private const uint RfidSwapReplyCode = 0xfe;
    private const uint RfidReplyPreservedMask = 0xff0000ffu;
    private const uint RfidReplySenderMask = 0x0000ff00u;
    private const uint RfidReplyRecipientMask = 0x00ff0000u;
    private const int RfidReplyAddressShift = 8;
}
