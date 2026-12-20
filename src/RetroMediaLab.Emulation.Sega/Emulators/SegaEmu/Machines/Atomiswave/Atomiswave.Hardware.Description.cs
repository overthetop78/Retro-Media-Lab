namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Atomiswave;

internal static class AtomiswaveHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (16 * MiB, 8 * MiB, 2 * MiB, 128 * KiB, 128 * KiB);
}
