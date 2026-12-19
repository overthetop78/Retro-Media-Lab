using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Constants.A4000ModelConstants;
using V = RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Constants.VidcConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Dictionaries;

internal static class AcornEmuA4000ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA4000, A4000BoardConstants.InitialFrameRate,
            V.DefaultWidth, V.DefaultHeight, V.PixelBytes, EmulationPixelFormat.Xrgb8888,
            C.DisplayAspectRatio, EmulationVideoStandard.Pal, A4000MachineFunctions.Create)
    ];
}
