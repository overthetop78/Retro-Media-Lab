namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{
    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        uint length = base.RawDma(
            input, inputLength, output);

        if (length < sizeof(uint))
            return length;

        uint header = output[0];

        if ((header & RfidReplyByteMask) == RfidSwapReplyCode)
        {
            output[0] =
                (header & RfidReplyPreservedMask)
                | ((header & RfidReplySenderMask) << RfidReplyAddressShift)
                | ((header & RfidReplyRecipientMask) >> RfidReplyAddressShift);
        }

        return length;
    }
}
