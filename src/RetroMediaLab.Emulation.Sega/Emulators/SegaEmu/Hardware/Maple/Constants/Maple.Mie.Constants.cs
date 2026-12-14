namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    private const int FirmwareCapacity = 0x10000;
    private const int ShortFirmwareChunkLength = 0x18;
    private const int LongFirmwareChunkLength = 0x1c;
    private const int FirmwareRequestHeaderLength = 4;
    private const int FirmwareAddressHighOffset = 2;
    private const int FirmwareAddressLowOffset = 3;
    private const int IdentityCapacity = 56;
    private const int IdentityFirstLength = 28;
    private const int IdentitySecondLength = 20;
    private const uint JvsReplyOrigin = 0x00200000u;
}

internal sealed unsafe partial class MapleMieImpl
{
    private const int JvsCommandCapacity = 256;
    private const int JvsReceiveCapacity = 258;
    private const int JvsNodeCount = 32;
    private const uint ShortJvsHeaderLength = 3;
    private const uint LongJvsHeaderLength = 8;
    private const int JvsBatchHeaderLength = 7;
    private const int JvsBatchCountOffset = 6;
    private const uint JvsRepeatCommand = 0x13;
    private const uint JvsReceiveCommand = 0x15;
    private const uint JvsSendCommand = 0x17;
    private const uint JvsRepeatFirstCommand = 0x19;
    private const uint JvsRepeatLastCommand = 0x21;
    private const uint JvsBatchCommand = 0x27;
    private const uint JvsReceiveSendCommand = 0x33;
    private const uint JvsReceiveBatchCommand = 0x35;
    private const uint JvsEepromWriteCommand = 0x0b;
    private const uint JvsEepromReadCommand = 0x03;
    private const uint JvsSerialSendCommand = 0x47;
    private const uint Hotd2FirmwareHash = 0xa6784e26;
    private const uint CrazyFirmwareHash = 0xa7c50459;
    private const uint AlternateCrazyFirmwareHash = 0xae841e36;
    private const byte FinalNodeSense = 0x8e;
    private const byte IntermediateNodeSense = 0x8f;
    private const uint ReceiveHeaderLength = 5 * sizeof(uint) + 3;
    private const uint EmptyReceiveFrameLength = 24;
}
