namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;
    internal const int CpuClockMegahertz = 200;
    internal const uint ExpandedRamBytes = 32 * MiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (16 * MiB, 8 * MiB, 2 * MiB, 2048 * KiB, 128 * KiB);
}
