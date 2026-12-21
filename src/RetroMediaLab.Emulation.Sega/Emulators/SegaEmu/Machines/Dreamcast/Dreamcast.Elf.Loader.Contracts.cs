using RetroMediaLab.Chips.CPU.Hitachi.SH4;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static unsafe partial class DreamcastElfLoader
{
    internal static partial bool LoadElf(Sh4FirmwareMemory addressSpace, string elf);
}
