using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;
using ModelBPlusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Dictionaries;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Dictionaries;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Dictionaries;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Dictionaries;

using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelB;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Dictionaries;

/// <summary>Catalogue des implémentations matérielles disponibles dans l'émulateur multimodèle AcornEmu.</summary>
/// <remarks>La fabrique et le cœur consultent ce catalogue pour sélectionner le montage du modèle demandé.</remarks>
internal static class ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.BbcMicroModelA, (double)BbcMicroModelConstants.CpuFrequencyHz / BbcMicroModelConstants.CyclesPerFrame,
            VideoConstants.Width, VideoConstants.Height, 4, EmulationPixelFormat.Xrgb8888, 4f / 3, EmulationVideoStandard.Pal,
            CreateModelA),
        new(MachineModel.BbcMicroModelB, (double)BbcMicroModelConstants.CpuFrequencyHz / BbcMicroModelConstants.CyclesPerFrame,
            VideoConstants.Width, VideoConstants.Height, 4, EmulationPixelFormat.Xrgb8888, 4f / 3, EmulationVideoStandard.Pal,
            CreateModelB),
        new(MachineModel.BbcMicroModelBPlus, (double)BbcMicroModelConstants.CpuFrequencyHz / BbcMicroModelConstants.CyclesPerFrame,
            VideoConstants.Width, VideoConstants.Height, 4, EmulationPixelFormat.Xrgb8888, 4f / 3, EmulationVideoStandard.Pal,
            CreateModelBPlus),
        .. AcornEmuMasterModelCatalog.All,
        .. AcornEmuSystemModelCatalog.All,
        .. AcornEmuAtomModelCatalog.All,
        .. AcornEmuElectronModelCatalog.All,
        .. Machines.Archimedes.Dictionaries.AcornEmuArchimedesModelCatalog.All,
        .. Machines.A3000.Dictionaries.AcornEmuA3000ModelCatalog.All,
        .. Machines.A3010.Dictionaries.AcornEmuA3010ModelCatalog.All,
        .. Machines.A3020.Dictionaries.AcornEmuA3020ModelCatalog.All,
        .. Machines.A4000.Dictionaries.AcornEmuA4000ModelCatalog.All
    ];

    private static BbcMicroModelABoard CreateModelA(MachineConfiguration configuration) => BbcMicroModelABoard.Create(configuration);
    private static BbcMicroModelBBoard CreateModelB(MachineConfiguration configuration) => BbcMicroModelBBoard.Create(configuration);
    private static IAcornMachine CreateModelBPlus(MachineConfiguration configuration)
        => ModelBPlusFunctions.MemoryBytes(configuration) == ModelBPlusConstants.ExpandedBytes
            ? BbcMicroModelBPlus128Board.Create(configuration)
            : BbcMicroModelBPlusBoard.Create(configuration);

    internal static AcornEmuModelDefinition Get(MachineConfiguration configuration)
    {
        if (SystemFunctions.IsModel(configuration) || AtomFunctions.IsModel(configuration) || ElectronFunctions.IsModel(configuration) || Arm26MachineFunctions.IsModel(configuration)) return Get(configuration.Model);
        var standard = VideoStandardFunctions.Resolve(configuration);
        var ntsc = standard == EmulationVideoStandard.Ntsc;
        return Get(configuration.Model) with
        {
            Region = standard,
            Height = ntsc ? VideoConstants.NtscHeight : VideoConstants.Height,
            FramesPerSecond = (double)BbcMicroModelConstants.CpuFrequencyHz / (ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame)
        };
    }

    internal static AcornEmuModelDefinition Get(MachineModel model) => All.SingleOrDefault(item => item.Model == model) ?? throw new NotSupportedException(model.ToString());
}
