using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Sony.Common.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sony.Common.Machines.Common.Constants;

namespace RetroMediaLab.Emulation.Sony.Common.Machines.Common.Dictionaries;

public static class MachineCatalog
{
    public static IReadOnlyList<EmulationMachineDefinition> All { get; } = ModelCatalog.All
        .Select(model => new EmulationMachineDefinition(model.Id, MachineConfigurationConstants.ResourceKey(model.Id), $"{EmulationModuleConstants.AssetPathPrefix}/Machines/{model.Id}.png")
        {
            Directories = model.Id switch
            {
                ModelConstants.Psp => [EmulationPathConstants.FirmwareDirectoryName, StorageSettingsFunctionsConstants.MemoryStickDirectoryName],
                ModelConstants.PlayStation or ModelConstants.PlayStation2 => [EmulationPathConstants.FirmwareDirectoryName, StorageSettingsFunctionsConstants.MemoryCardDirectoryName],
                _ => [EmulationPathConstants.FirmwareDirectoryName]
            }
        })
        .ToArray();
}
