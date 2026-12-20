using RetroMediaLab.Emulation;
using EmulationModuleConstants = RetroMediaLab.Emulation.Acorn.Common.Constants.EmulationModuleConstants;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Dictionaries;

public static class MachineCatalog
{
    private static readonly IReadOnlyDictionary<MachineModel, string?> ImagePaths = new Dictionary<MachineModel, string?>
    {
        [MachineModel.BbcMicroModelA] = EmulationModuleConstants.BbcMicroImagePath,
        [MachineModel.BbcMicroModelB] = EmulationModuleConstants.BbcMicroImagePath,
        [MachineModel.BbcMicroModelBPlus] = EmulationModuleConstants.BbcMicroImagePath,
        [MachineModel.BbcMicroModelBPlus128] = EmulationModuleConstants.BbcMicroImagePath,
        [MachineModel.BbcMaster128] = EmulationModuleConstants.Master128ImagePath,
        [MachineModel.BbcMasterET] = EmulationModuleConstants.Master128ImagePath,
        [MachineModel.BbcMasterCompact] = EmulationModuleConstants.Master128ImagePath,
        [MachineModel.AcornSystem1] = EmulationModuleConstants.System1ImagePath,
        [MachineModel.AcornSystem2] = EmulationModuleConstants.System2ImagePath,
        [MachineModel.AcornSystem3] = EmulationModuleConstants.System3ImagePath,
        [MachineModel.AcornSystem4] = EmulationModuleConstants.System4ImagePath,
        [MachineModel.AcornSystem5] = EmulationModuleConstants.System5ImagePath,
        [MachineModel.AcornAtom] = EmulationModuleConstants.AtomImagePath,
        [MachineModel.AcornElectron] = EmulationModuleConstants.ElectronImagePath,
        [MachineModel.AcornArchimedes] = EmulationModuleConstants.ArchimedesImagePath,
        [MachineModel.AcornA3000] = EmulationModuleConstants.A3000ImagePath,
        [MachineModel.AcornA3010] = null,
        [MachineModel.AcornA3020] = null,
        [MachineModel.AcornA4000] = null
    };

    public static IReadOnlyList<EmulationMachineDefinition> All { get; } = ModelCatalog.All
        .Where(model => model.Id != BbcMicroModelConstants.ModelBPlus128Id)
        .Select(model => new EmulationMachineDefinition(model.Id, model.DisplayResourceKey,
            ImagePaths[ModelCatalog.Parse(model.Id)])).ToArray();
}
