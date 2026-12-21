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
        _dreamcast!.AicaChip.ConfigureArm7(GetOption(OptionConstants.DreamcastArm7) != OptionConstants.Interpreter);
        string dspMode = GetOption(OptionConstants.DreamcastDsp);
        _dreamcast!.AicaChip.ConfigureDsp(dspMode is OptionConstants.Interpreter or OptionConstants.Dynarec,
            dspMode == OptionConstants.Dynarec);
        _dreamcast!.Options.ThreadedRendering.Configure(GetOption(OptionConstants.DreamcastThreadedRendering) == EmulationSettingConstants.Enabled);
        _dreamcast!.Options.VblankPacing.Configure(true);
    }
}
