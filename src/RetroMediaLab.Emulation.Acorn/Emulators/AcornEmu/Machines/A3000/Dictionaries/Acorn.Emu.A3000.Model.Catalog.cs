using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants;
using A3000ModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Constants.A3000ModelConstants;
using VidcChip = RetroMediaLab.Chips.Video.VLSI.VL86C310.Services.Vl86C310;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Dictionaries;

internal static class AcornEmuA3000ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3000, A3000BoardConstants.InitialFrameRate,
            VidcChip.VideoDescription.Width, VidcChip.VideoDescription.Height, VidcChip.VideoDescription.PixelBytes, EmulationPixelFormat.Xrgb8888,
            A3000ModelConstants.DisplayAspectRatio, EmulationVideoStandard.Pal, A3000MachineFunctions.Create)
    ];
}
