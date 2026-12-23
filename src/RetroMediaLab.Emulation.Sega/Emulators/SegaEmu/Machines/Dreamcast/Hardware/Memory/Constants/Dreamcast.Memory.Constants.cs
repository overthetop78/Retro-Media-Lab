namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private const uint Megabyte = 1024 * 1024;
    private const uint MaximumVramSize = 16 * Megabyte;
    private const uint MaximumAramSize = 8 * Megabyte;
    private const uint RamStartOffset = 0;
    private const uint Area0AddressMask = 0x01FFFFFF;
    private const uint NvMemoryWindowStart = 0x00200000;
}
