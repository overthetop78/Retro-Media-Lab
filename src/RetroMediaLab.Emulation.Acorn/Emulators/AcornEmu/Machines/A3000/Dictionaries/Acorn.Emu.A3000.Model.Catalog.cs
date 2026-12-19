using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Constants.A3000ModelConstants;
using V = RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Constants.VidcConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Dictionaries;

internal static class AcornEmuA3000ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3000, A3000BoardConstants.InitialFrameRate,
            V.DefaultWidth, V.DefaultHeight, V.PixelBytes, EmulationPixelFormat.Xrgb8888,
            C.DisplayAspectRatio, EmulationVideoStandard.Pal, A3000MachineFunctions.Create)
    ];
}
