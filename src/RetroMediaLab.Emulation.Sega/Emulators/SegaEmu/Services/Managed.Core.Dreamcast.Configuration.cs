using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    internal bool DreamcastUseDynarec { get; set; } = true;

    private void ConfigureDreamcastExecution()
    {
        _dreamcast!.HostStorage.Configure(_systemDirectory, _contentDirectory, _saveDirectory, _firmwarePaths);
        bool useDynarec = DreamcastUseDynarec && GetOption(OptionConstants.DreamcastCpu) != OptionConstants.Interpreter;
        _dreamcast!.Options.DynarecEnabled.Configure(useDynarec);
        _dreamcast.Options.CpuCycleRatio.Configure(Number(OptionConstants.DreamcastCpuCycleRatio, _dreamcast.Sh4.CpuCycleRatio));
        _dreamcast.Options.Region.Configure(DreamcastRegion(GetOption("region_detect")));
        _dreamcast.Options.Broadcast.Configure(GetOption("vdp_mode") switch
        {
            "50hz" => DreamcastConfigurationConstants.PalBroadcast,
            "60hz" => DreamcastConfigurationConstants.NtscBroadcast,
            _ => DreamcastConfigurationConstants.AutomaticBroadcast
        });
        _dreamcast!.AicaChip.ConfigureArm7(GetOption(OptionConstants.DreamcastArm7) != OptionConstants.Interpreter);
        string dspMode = GetOption(OptionConstants.DreamcastDsp);
        _dreamcast!.AicaChip.ConfigureDsp(dspMode is OptionConstants.Interpreter or OptionConstants.Dynarec,
            dspMode == OptionConstants.Dynarec);
        _dreamcast!.Options.ThreadedRendering.Configure(GetOption(OptionConstants.DreamcastThreadedRendering) == EmulationSettingConstants.Enabled);
        _dreamcast!.Options.VblankPacing.Configure(true);
    }

    internal static int DreamcastRegion(string value) => value switch
    {
        "pal" => DreamcastConfigurationConstants.EuropeRegion,
        "ntsc-u" => DreamcastConfigurationConstants.UsaRegion,
        "ntsc-j" => DreamcastConfigurationConstants.JapanRegion,
        _ => DreamcastConfigurationConstants.AutomaticRegion
    };
}
