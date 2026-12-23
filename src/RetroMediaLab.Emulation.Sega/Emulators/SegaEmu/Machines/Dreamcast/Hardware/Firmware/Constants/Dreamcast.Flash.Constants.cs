namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed partial class DreamcastFlashChip
{
    private static ReadOnlySpan<byte> MagicCookie => "KATANA_FLASH____"u8;
    internal const int BlockSize = 0x40;
    internal const int BitmapBlocks = BlockSize * 8;
    internal const int BitmapBytes = BitmapBlocks * 64;

    internal const int FactoryPartition = 0;
    internal const int ReservedPartition = 1;
    internal const int UserPartition = 2;
    internal const int GamePartition = 3;
    internal const int UnknownPartition = 4;
    internal const int PartitionCount = 5;

    internal const int UserSystemConfiguration = 0x05;
    internal const int UserInternet = 0x80;
    internal const int UserIsp1 = 0xc0;
    internal const int UserIsp2 = 0xc6;
    internal const int UserBba = 0xe0;
}

internal unsafe partial struct DreamcastFlashBbaBlock
{
    internal const byte DhcpMethod = 1;
    internal const byte StaticMethod = 3;
}
