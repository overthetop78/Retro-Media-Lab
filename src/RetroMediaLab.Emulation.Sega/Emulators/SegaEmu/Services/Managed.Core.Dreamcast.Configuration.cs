using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    internal bool DreamcastUseDynarec { get; set; } = true;

    private bool ConfigureDreamcastExecution()
    {
        DreamcastHostStorage.Configure(_systemDirectory, _contentDirectory, _saveDirectory, _firmwarePaths);
        bool useDynarec = DreamcastUseDynarec && GetOption(OptionConstants.DreamcastCpu) != OptionConstants.Interpreter;
        DreamcastOptions.DynarecEnabled.Configure(useDynarec);
        AicaMachine.ConfigureArm7(GetOption(OptionConstants.DreamcastArm7) != OptionConstants.Interpreter);
        string dspMode = GetOption(OptionConstants.DreamcastDsp);
        AicaMachine.ConfigureDsp(dspMode is OptionConstants.Interpreter or OptionConstants.Dynarec,
            dspMode == OptionConstants.Dynarec);
        DreamcastOptions.ThreadedRendering.Configure(GetOption(OptionConstants.DreamcastThreadedRendering) == EmulationSettingConstants.Enabled);
        DreamcastOptions.VblankPacing.Configure(true);
        return useDynarec;
    }
}
