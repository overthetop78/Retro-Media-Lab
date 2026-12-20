using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants;
using ArchimedesModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Constants.ArchimedesModelConstants;
using VidcChip = RetroMediaLab.Chips.Video.VLSI.VL86C310.Services.Vl86C310;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Dictionaries;

internal static class AcornEmuArchimedesModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornArchimedes, ArchimedesBoardConstants.InitialFrameRate,
            VidcChip.VideoDescription.Width, VidcChip.VideoDescription.Height, VidcChip.VideoDescription.PixelBytes, EmulationPixelFormat.Xrgb8888,
            ArchimedesModelConstants.DisplayAspectRatio, EmulationVideoStandard.Pal, ArchimedesMachineFunctions.Create)
    ];
}
