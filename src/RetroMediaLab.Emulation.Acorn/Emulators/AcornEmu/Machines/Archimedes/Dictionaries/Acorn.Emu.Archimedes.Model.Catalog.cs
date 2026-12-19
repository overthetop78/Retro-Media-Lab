using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Constants.ArchimedesModelConstants;
using V = RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Constants.VidcConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Dictionaries;

internal static class AcornEmuArchimedesModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornArchimedes, ArchimedesBoardConstants.InitialFrameRate,
            V.DefaultWidth, V.DefaultHeight, V.PixelBytes, EmulationPixelFormat.Xrgb8888,
            C.DisplayAspectRatio, EmulationVideoStandard.Pal, ArchimedesMachineFunctions.Create)
    ];
}
