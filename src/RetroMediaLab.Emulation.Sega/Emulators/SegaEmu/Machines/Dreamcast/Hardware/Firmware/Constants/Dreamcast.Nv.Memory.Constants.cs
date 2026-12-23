namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastNvMemory
{
    private const string RomPrefix = "dc_";
    internal const string SystemSettingsFileName = "dreamcast_system_settings.bin";
    private const uint NativeRomCodeLimit = 0x200000;
}
