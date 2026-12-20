using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using AtomVideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Constants.AtomVideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Dictionaries;

internal static class AcornEmuAtomModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornAtom, AtomVideoConstants.FramesPerSecond, AtomVideoConstants.Width, AtomVideoConstants.Height, AtomVideoConstants.PixelBytes,
            EmulationPixelFormat.Xrgb8888, AtomVideoConstants.AspectRatio, EmulationVideoStandard.Ntsc, AtomFunctions.Create)
    ];
}
