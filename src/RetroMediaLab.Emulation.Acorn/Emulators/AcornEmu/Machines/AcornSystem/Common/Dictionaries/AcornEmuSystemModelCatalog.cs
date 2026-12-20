using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using SystemModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.AcornSystem.Constants.SystemModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Dictionaries;

internal static class AcornEmuSystemModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } = SystemModelCatalog.All.Select(model =>
        new AcornEmuModelDefinition(model.Model, SystemModelConstants.FrameRate, SystemModelConstants.PixelsWide,
            model.Model == MachineModel.AcornSystem1 ? SystemModelConstants.KeypadPixelsHigh : SystemModelConstants.PixelsHigh,
            SystemModelConstants.PixelBytes, EmulationPixelFormat.Xrgb8888,
            model.Model == MachineModel.AcornSystem1 ? SystemModelConstants.KeypadAspect : SystemModelConstants.ScreenAspect,
            EmulationVideoStandard.Pal, SystemFunctions.Create)).ToArray();
}
