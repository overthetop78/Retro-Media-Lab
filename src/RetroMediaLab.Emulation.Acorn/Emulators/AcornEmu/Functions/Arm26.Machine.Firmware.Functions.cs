using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.HardDisks;
using ArchimedesFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Functions.ArchimedesMachineFunctions;
using A3000Functions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Functions.A3000MachineFunctions;
using A3010Functions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Functions.A3010MachineFunctions;
using A3020Functions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Functions.A3020MachineFunctions;
using A4000Functions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Functions.A4000MachineFunctions;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

// Sélection de la machine ; son implémentation appartient à son dossier Machines/<Machine>.
internal static partial class Arm26MachineFunctions
{
    internal static IReadOnlyList<FirmwareSlot> Slots(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Slots(configuration),
        MachineModel.AcornA3000 => A3000Functions.Slots(configuration),
        MachineModel.AcornA3010 => A3010Functions.Slots(configuration),
        MachineModel.AcornA3020 => A3020Functions.Slots(configuration),
        MachineModel.AcornA4000 => A4000Functions.Slots(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFirmwareFileAsync(
        MachineConfiguration configuration, string path, bool supportsArthur, CancellationToken cancellationToken) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.ScanFirmwareFileAsync(configuration, path, supportsArthur, cancellationToken),
        MachineModel.AcornA3000 => A3000Functions.ScanFirmwareFileAsync(configuration, path, supportsArthur, cancellationToken),
        MachineModel.AcornA3010 => A3010Functions.ScanFirmwareFileAsync(configuration, path, supportsArthur, cancellationToken),
        MachineModel.AcornA3020 => A3020Functions.ScanFirmwareFileAsync(configuration, path, supportsArthur, cancellationToken),
        MachineModel.AcornA4000 => A4000Functions.ScanFirmwareFileAsync(configuration, path, supportsArthur, cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static byte[] ReadSystemRom(MachineConfiguration configuration, bool supportsArthur) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.ReadSystemRom(configuration, supportsArthur),
        MachineModel.AcornA3000 => A3000Functions.ReadSystemRom(configuration, supportsArthur),
        MachineModel.AcornA3010 => A3010Functions.ReadSystemRom(configuration, supportsArthur),
        MachineModel.AcornA3020 => A3020Functions.ReadSystemRom(configuration, supportsArthur),
        MachineModel.AcornA4000 => A4000Functions.ReadSystemRom(configuration, supportsArthur),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };
}
