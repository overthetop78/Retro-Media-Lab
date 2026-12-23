namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastDescramblerConstants
{
    internal const int MaximumChunkSize = 2 * 1024 * 1024;
    internal const int BlockSize = 32;
    internal const uint SeedMultiplier = 2109;
    internal const uint SeedIncrement = 9273;
    internal const uint SeedMask = 0x7fff;
    internal const uint IndexBias = 0xc000;
    internal const uint IndexMask = 0xffff;
    internal const int IndexShift = 16;
}
