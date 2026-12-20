using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants;
using A3020ModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Constants.A3020ModelConstants;
using Arm250Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Dictionaries;

internal static class AcornEmuA3020ModelCatalog
{
    internal static IReadOnlyList<AcornEmuModelDefinition> All { get; } =
    [
        new(MachineModel.AcornA3020, A3020BoardConstants.InitialFrameRate,
            Arm250Chip.HardwareDescription.VideoWidth, Arm250Chip.HardwareDescription.VideoHeight, Arm250Chip.HardwareDescription.VideoPixelBytes, EmulationPixelFormat.Xrgb8888,
            A3020ModelConstants.DisplayAspectRatio, EmulationVideoStandard.Pal, A3020MachineFunctions.Create)
    ];
}
