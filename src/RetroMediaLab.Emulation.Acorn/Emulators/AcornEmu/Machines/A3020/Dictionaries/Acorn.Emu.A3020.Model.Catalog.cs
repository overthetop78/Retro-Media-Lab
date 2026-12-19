using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Constants.A3020ModelConstants;
using V = RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Constants.VidcConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Dictionaries;

internal static class AcornEmuA3020ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3020, A3020BoardConstants.InitialFrameRate,
            V.DefaultWidth, V.DefaultHeight, V.PixelBytes, EmulationPixelFormat.Xrgb8888,
            C.DisplayAspectRatio, EmulationVideoStandard.Pal, A3020MachineFunctions.Create)
    ];
}
