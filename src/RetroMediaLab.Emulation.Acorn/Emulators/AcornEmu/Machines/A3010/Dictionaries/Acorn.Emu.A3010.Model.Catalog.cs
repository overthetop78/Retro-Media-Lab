using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Constants;
using A3010ModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Constants.A3010ModelConstants;
using Arm250Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Dictionaries;

internal static class AcornEmuA3010ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3010, A3010BoardConstants.InitialFrameRate,
            Arm250Chip.HardwareDescription.VideoWidth, Arm250Chip.HardwareDescription.VideoHeight, Arm250Chip.HardwareDescription.VideoPixelBytes, EmulationPixelFormat.Xrgb8888,
            A3010ModelConstants.DisplayAspectRatio, EmulationVideoStandard.Pal, A3010MachineFunctions.Create)
    ];
}
