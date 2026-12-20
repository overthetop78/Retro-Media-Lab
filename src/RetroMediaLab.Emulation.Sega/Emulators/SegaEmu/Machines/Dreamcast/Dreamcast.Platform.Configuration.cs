using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void SetPlatform(Sh4PlatformSystem system)
    {
        var platform = Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        switch (system)
        {
            case Sh4PlatformSystem.Dreamcast:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    DreamcastHardwareDescription.Memory;
                if (DreamcastOptions.RamMod32MB.Value)
                    platform.RamSize = DreamcastHardwareDescription.ExpandedRamBytes;
                break;
            case Sh4PlatformSystem.Naomi:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.NaomiHardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.Naomi2:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi2.Naomi2HardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.Atomiswave:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Atomiswave.AtomiswaveHardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.SystemSp:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.SystemSp.SystemSpHardwareDescription.Memory;
                break;
            default:
                Sh4Machine.Die("Unsupported platform");
                break;
        }
        platform.System = system;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, platform.IsArcade,
            platform.System == Sh4PlatformSystem.Naomi2));
        Sh4.InitializeMappings();
    }
}
