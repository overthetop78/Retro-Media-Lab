using NativeModelCatalog = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Dictionaries.ModelCatalog;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Factories;

internal sealed partial class NintendoEmuMachineFactory
{
    public int GetControllerPortCount(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).InputGroupCount;
    public MachineConfiguration ApplyInputConfiguration(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).PrepareInput(configuration);
    public MachineConfiguration SelectConfiguration(MachineConfiguration configuration) => ApplyInputConfiguration(configuration);
    public EmulationInputSnapshot MapInput(EmulationInputSnapshot snapshot, MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).MapInput(snapshot, configuration);
}
