using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants;
using A4000ModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Constants.A4000ModelConstants;
using Arm250Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Dictionaries;

internal static class AcornEmuA4000ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA4000, A4000BoardConstants.InitialFrameRate,
            Arm250Chip.HardwareDescription.VideoWidth, Arm250Chip.HardwareDescription.VideoHeight, Arm250Chip.HardwareDescription.VideoPixelBytes, EmulationPixelFormat.Xrgb8888,
            A4000ModelConstants.DisplayAspectRatio, EmulationVideoStandard.Pal, A4000MachineFunctions.Create)
    ];
}
