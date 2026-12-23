namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal static class DreamcastGdRomHleConstants
{
    internal const uint SyscallGdRom = 0x00;
    internal const int SectorModeWordCount = 4;
    internal const int CommandWordCount = 4;
    internal const int SectorBytes = 2048;
    internal const int SectorWords = SectorBytes / sizeof(uint);
    internal const uint MaximumTransferSectors = uint.MaxValue / SectorBytes;
    internal const uint IllegalRequestError = 5;
    internal const uint InvalidFieldError = 0x24;
    internal const int TocWords = 102;
    internal const int TocBytes = TocWords * sizeof(uint);
    internal const int SubcodeBufferBytes = 100;
    internal const uint DmaSectorBatch = 5;
    internal const int DmaBatchBytes = (int)DmaSectorBatch * SectorBytes;
    internal const int DmaBatchDelayCycles = 1_000_000;
    internal const int DmaCyclesPerByte = 2;
    internal static ReadOnlySpan<byte> VersionData => "GDC Version 1.10 1999-03-31\u0002"u8;
}
