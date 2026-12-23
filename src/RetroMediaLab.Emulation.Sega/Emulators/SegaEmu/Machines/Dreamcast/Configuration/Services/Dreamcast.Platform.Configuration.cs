using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ConfigurePlatform()
    {
        var platform = Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
            DreamcastHardwareConstants.Memory;
        if (Options.RamMod32MB.Value)
            platform.RamSize = DreamcastHardwareConstants.ExpandedRamBytes;
        platform.System = Sh4PlatformSystem.Dreamcast;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, false, false));
        Sh4.InitializeMappings();
    }
}
