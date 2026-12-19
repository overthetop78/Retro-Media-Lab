using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Constants.A3010ModelConstants;
using V = RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Constants.VidcConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Dictionaries;

internal static class AcornEmuA3010ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3010, A3010BoardConstants.InitialFrameRate,
            V.DefaultWidth, V.DefaultHeight, V.PixelBytes, EmulationPixelFormat.Xrgb8888,
            C.DisplayAspectRatio, EmulationVideoStandard.Pal, A3010MachineFunctions.Create)
    ];
}
