using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Dictionaries;

internal static class AcornEmuElectronModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornElectron, ElectronUla.VideoFrameRate, ElectronUla.VideoWidth, ElectronUla.VideoHeight, ElectronUla.VideoPixelBytes,
            EmulationPixelFormat.Xrgb8888, ElectronUla.VideoAspectRatio, EmulationVideoStandard.Pal, ElectronFunctions.Create)
    ];
}
