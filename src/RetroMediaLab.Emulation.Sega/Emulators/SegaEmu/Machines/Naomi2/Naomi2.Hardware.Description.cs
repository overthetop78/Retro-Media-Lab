namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi2;

internal static class Naomi2HardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (32 * MiB, 16 * MiB, 8 * MiB, 2048 * KiB, 32 * KiB);
}
