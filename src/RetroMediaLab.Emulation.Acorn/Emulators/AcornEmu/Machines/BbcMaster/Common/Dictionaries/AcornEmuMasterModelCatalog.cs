using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using MasterModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMaster.Constants.MasterModelConstants;
using Video = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;
using Bbc = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants.BbcMicroModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Dictionaries;

internal static class AcornEmuMasterModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } = [
        Create(MachineModel.BbcMaster128), Create(MachineModel.BbcMasterET), Create(MachineModel.BbcMasterCompact)
    ];
    private static AcornEmuModelDefinition Create(MachineModel model) => new(model,
        (double)MasterModelConstants.CpuFrequency / Bbc.CyclesPerFrame, Video.Width, Video.Height,
        MasterModelConstants.PixelBytes, EmulationPixelFormat.Xrgb8888, MasterModelConstants.AspectRatio, EmulationVideoStandard.Pal, MasterFunctions.Create);
}
