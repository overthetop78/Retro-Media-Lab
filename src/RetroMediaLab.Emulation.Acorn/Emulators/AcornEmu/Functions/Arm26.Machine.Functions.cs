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
    internal static bool IsModel(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.IsModel(configuration),
        MachineModel.AcornA3000 => A3000Functions.IsModel(configuration),
        MachineModel.AcornA3010 => A3010Functions.IsModel(configuration),
        MachineModel.AcornA3020 => A3020Functions.IsModel(configuration),
        MachineModel.AcornA4000 => A4000Functions.IsModel(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool IsModel(MachineModel model) => model is MachineModel.AcornArchimedes or MachineModel.AcornA3000 or MachineModel.AcornA3010 or MachineModel.AcornA3020 or MachineModel.AcornA4000;

    internal static bool IsIntegrated(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.IsIntegrated(configuration),
        MachineModel.AcornA3000 => A3000Functions.IsIntegrated(configuration),
        MachineModel.AcornA3010 => A3010Functions.IsIntegrated(configuration),
        MachineModel.AcornA3020 => A3020Functions.IsIntegrated(configuration),
        MachineModel.AcornA4000 => A4000Functions.IsIntegrated(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool IsIntegrated(MachineModel model) => model is MachineModel.AcornA3010 or MachineModel.AcornA3020 or MachineModel.AcornA4000;

    internal static int DefaultMemoryKib(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.DefaultMemoryKib(configuration),
        MachineModel.AcornA3000 => A3000Functions.DefaultMemoryKib(configuration),
        MachineModel.AcornA3010 => A3010Functions.DefaultMemoryKib(configuration),
        MachineModel.AcornA3020 => A3020Functions.DefaultMemoryKib(configuration),
        MachineModel.AcornA4000 => A4000Functions.DefaultMemoryKib(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool HasIde(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HasIde(configuration),
        MachineModel.AcornA3000 => A3000Functions.HasIde(configuration),
        MachineModel.AcornA3010 => A3010Functions.HasIde(configuration),
        MachineModel.AcornA3020 => A3020Functions.HasIde(configuration),
        MachineModel.AcornA4000 => A4000Functions.HasIde(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static int HardDiskDriveCount(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HardDiskDriveCount(configuration),
        MachineModel.AcornA3000 => A3000Functions.HardDiskDriveCount(configuration),
        MachineModel.AcornA3010 => A3010Functions.HardDiskDriveCount(configuration),
        MachineModel.AcornA3020 => A3020Functions.HardDiskDriveCount(configuration),
        MachineModel.AcornA4000 => A4000Functions.HardDiskDriveCount(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool IsA3000(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.IsA3000(configuration),
        MachineModel.AcornA3000 => A3000Functions.IsA3000(configuration),
        MachineModel.AcornA3010 => A3010Functions.IsA3000(configuration),
        MachineModel.AcornA3020 => A3020Functions.IsA3000(configuration),
        MachineModel.AcornA4000 => A4000Functions.IsA3000(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool SupportsArthur(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.SupportsArthur(configuration),
        MachineModel.AcornA3000 => A3000Functions.SupportsArthur(configuration),
        MachineModel.AcornA3010 => A3010Functions.SupportsArthur(configuration),
        MachineModel.AcornA3020 => A3020Functions.SupportsArthur(configuration),
        MachineModel.AcornA4000 => A4000Functions.SupportsArthur(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static int FloppyDriveCount(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.FloppyDriveCount(configuration),
        MachineModel.AcornA3000 => A3000Functions.FloppyDriveCount(configuration),
        MachineModel.AcornA3010 => A3010Functions.FloppyDriveCount(configuration),
        MachineModel.AcornA3020 => A3020Functions.FloppyDriveCount(configuration),
        MachineModel.AcornA4000 => A4000Functions.FloppyDriveCount(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyDictionary<string, string> Defaults(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Defaults(configuration),
        MachineModel.AcornA3000 => A3000Functions.Defaults(configuration),
        MachineModel.AcornA3010 => A3010Functions.Defaults(configuration),
        MachineModel.AcornA3020 => A3020Functions.Defaults(configuration),
        MachineModel.AcornA4000 => A4000Functions.Defaults(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static Arm26Model Processor(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Processor(configuration),
        MachineModel.AcornA3000 => A3000Functions.Processor(configuration),
        MachineModel.AcornA3010 => A3010Functions.Processor(configuration),
        MachineModel.AcornA3020 => A3020Functions.Processor(configuration),
        MachineModel.AcornA4000 => A4000Functions.Processor(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool UseDynarec(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.UseDynarec(configuration),
        MachineModel.AcornA3000 => A3000Functions.UseDynarec(configuration),
        MachineModel.AcornA3010 => A3010Functions.UseDynarec(configuration),
        MachineModel.AcornA3020 => A3020Functions.UseDynarec(configuration),
        MachineModel.AcornA4000 => A4000Functions.UseDynarec(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static MemcRevision MemoryController(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.MemoryController(configuration),
        MachineModel.AcornA3000 => A3000Functions.MemoryController(configuration),
        MachineModel.AcornA3010 => A3010Functions.MemoryController(configuration),
        MachineModel.AcornA3020 => A3020Functions.MemoryController(configuration),
        MachineModel.AcornA4000 => A4000Functions.MemoryController(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static int MemoryBytes(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.MemoryBytes(configuration),
        MachineModel.AcornA3000 => A3000Functions.MemoryBytes(configuration),
        MachineModel.AcornA3010 => A3010Functions.MemoryBytes(configuration),
        MachineModel.AcornA3020 => A3020Functions.MemoryBytes(configuration),
        MachineModel.AcornA4000 => A4000Functions.MemoryBytes(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool HasSt506(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HasSt506(configuration),
        MachineModel.AcornA3000 => A3000Functions.HasSt506(configuration),
        MachineModel.AcornA3010 => A3010Functions.HasSt506(configuration),
        MachineModel.AcornA3020 => A3020Functions.HasSt506(configuration),
        MachineModel.AcornA4000 => A4000Functions.HasSt506(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool HasSerialPort(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HasSerialPort(configuration),
        MachineModel.AcornA3000 => A3000Functions.HasSerialPort(configuration),
        MachineModel.AcornA3010 => A3010Functions.HasSerialPort(configuration),
        MachineModel.AcornA3020 => A3020Functions.HasSerialPort(configuration),
        MachineModel.AcornA4000 => A4000Functions.HasSerialPort(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IAcornMachine Create(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Create(configuration),
        MachineModel.AcornA3000 => A3000Functions.Create(configuration),
        MachineModel.AcornA3010 => A3010Functions.Create(configuration),
        MachineModel.AcornA3020 => A3020Functions.Create(configuration),
        MachineModel.AcornA4000 => A4000Functions.Create(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<EmulationSettingsBlock> Describe(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Describe(configuration),
        MachineModel.AcornA3000 => A3000Functions.Describe(configuration),
        MachineModel.AcornA3010 => A3010Functions.Describe(configuration),
        MachineModel.AcornA3020 => A3020Functions.Describe(configuration),
        MachineModel.AcornA4000 => A4000Functions.Describe(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static EmulationConfigurationSummary Summary(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Summary(configuration),
        MachineModel.AcornA3000 => A3000Functions.Summary(configuration),
        MachineModel.AcornA3010 => A3010Functions.Summary(configuration),
        MachineModel.AcornA3020 => A3020Functions.Summary(configuration),
        MachineModel.AcornA4000 => A4000Functions.Summary(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.KeyboardDefinitions(),
        MachineModel.AcornA3000 => A3000Functions.KeyboardDefinitions(),
        MachineModel.AcornA3010 => A3010Functions.KeyboardDefinitions(),
        MachineModel.AcornA3020 => A3020Functions.KeyboardDefinitions(),
        MachineModel.AcornA4000 => A4000Functions.KeyboardDefinitions(),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static EmulationInputSnapshot MapInput(EmulationInputSnapshot snapshot, MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.MapInput(snapshot, configuration),
        MachineModel.AcornA3000 => A3000Functions.MapInput(snapshot, configuration),
        MachineModel.AcornA3010 => A3010Functions.MapInput(snapshot, configuration),
        MachineModel.AcornA3020 => A3020Functions.MapInput(snapshot, configuration),
        MachineModel.AcornA4000 => A4000Functions.MapInput(snapshot, configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static void Validate(MachineConfiguration configuration)
    {
        switch (configuration.Model)
        {
            case MachineModel.AcornArchimedes: ArchimedesFunctions.Validate(configuration); return;
            case MachineModel.AcornA3000: A3000Functions.Validate(configuration); return;
            case MachineModel.AcornA3010: A3010Functions.Validate(configuration); return;
            case MachineModel.AcornA3020: A3020Functions.Validate(configuration); return;
            case MachineModel.AcornA4000: A4000Functions.Validate(configuration); return;
            default: throw new ArgumentOutOfRangeException(nameof(configuration));
        }
    }
}
