namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{
    private void Validate86Subcommand(uint subcode)
    {
        switch (subcode)
        {
            case JvsRepeatCommand:
                ValidateJvsRequest(ShortJvsHeaderLength);
                break;

            case JvsReceiveCommand:
                EnsureReadable(2);

                if (DmaBufferIn[1] >= _receiveLength.Length)
                    ThrowInvalidJvsCommand();

                if (_hotd2p && DmaCountIn >= ShortJvsHeaderLength)
                {
                    ValidateJvsRequest(
                        DmaCountIn >= LongJvsHeaderLength ? LongJvsHeaderLength : ShortJvsHeaderLength);
                }

                break;

            case JvsSendCommand:
            case JvsRepeatFirstCommand:
            case JvsRepeatLastCommand:
            case JvsReceiveSendCommand:
                ValidateJvsRequest(
                    DmaCountIn >= LongJvsHeaderLength ? LongJvsHeaderLength : ShortJvsHeaderLength);
                break;

            case JvsBatchCommand:
            case JvsReceiveBatchCommand:
                ValidateJvsBatch();
                break;

            case JvsEepromWriteCommand:
                EnsureReadable(4);

                int address =
                    DmaBufferIn[1] % _eeprom.Length;

                int size = Math.Min(
                    _eeprom.Length - address,
                    DmaBufferIn[2]);

                EnsureReadable((uint)(4 + size));
                break;

            case JvsEepromReadCommand:
                EnsureReadable(2);
                break;

            case JvsSerialSendCommand:
                EnsureReadable(5);
                break;
        }
    }

    private void ValidateJvsRequest(uint headerLength)
    {
        EnsureReadable(headerLength);

        uint length = DmaBufferIn[headerLength - 1];

        EnsureReadable(headerLength + length);
    }

    private void ValidateJvsBatch()
    {
        EnsureReadable(JvsBatchHeaderLength);

        uint count = DmaBufferIn[JvsBatchCountOffset];
        uint index = JvsBatchHeaderLength;

        for (uint i = 0; i < count; i++)
        {
            EnsureReadable(index + 2);

            uint length = DmaBufferIn[index + 1];

            index += 2;

            EnsureReadable(index + length);

            index += length;
        }
    }

    private static void ThrowInvalidJvsCommand()
    {
        throw new MapleFrameException(
            MapleFrameDiagnostics.InvalidMIEJVSCommand);
    }
}
