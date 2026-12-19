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
    internal static bool FloppyConnected(MachineConfiguration configuration, int drive) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.FloppyConnected(configuration, drive),
        MachineModel.AcornA3000 => A3000Functions.FloppyConnected(configuration, drive),
        MachineModel.AcornA3010 => A3010Functions.FloppyConnected(configuration, drive),
        MachineModel.AcornA3020 => A3020Functions.FloppyConnected(configuration, drive),
        MachineModel.AcornA4000 => A4000Functions.FloppyConnected(configuration, drive),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static bool HardDiskConnected(MachineConfiguration configuration, int unit) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HardDiskConnected(configuration, unit),
        MachineModel.AcornA3000 => A3000Functions.HardDiskConnected(configuration, unit),
        MachineModel.AcornA3010 => A3010Functions.HardDiskConnected(configuration, unit),
        MachineModel.AcornA3020 => A3020Functions.HardDiskConnected(configuration, unit),
        MachineModel.AcornA4000 => A4000Functions.HardDiskConnected(configuration, unit),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static string DriveModel(MachineConfiguration configuration, int drive) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.DriveModel(configuration, drive),
        MachineModel.AcornA3000 => A3000Functions.DriveModel(configuration, drive),
        MachineModel.AcornA3010 => A3010Functions.DriveModel(configuration, drive),
        MachineModel.AcornA3020 => A3020Functions.DriveModel(configuration, drive),
        MachineModel.AcornA4000 => A4000Functions.DriveModel(configuration, drive),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<EmulationMediaDevice> FloppyDevices(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.FloppyDevices(configuration),
        MachineModel.AcornA3000 => A3000Functions.FloppyDevices(configuration),
        MachineModel.AcornA3010 => A3010Functions.FloppyDevices(configuration),
        MachineModel.AcornA3020 => A3020Functions.FloppyDevices(configuration),
        MachineModel.AcornA4000 => A4000Functions.FloppyDevices(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<EmulationMediaDevice> HardDiskDevices(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.HardDiskDevices(configuration),
        MachineModel.AcornA3000 => A3000Functions.HardDiskDevices(configuration),
        MachineModel.AcornA3010 => A3010Functions.HardDiskDevices(configuration),
        MachineModel.AcornA3020 => A3020Functions.HardDiskDevices(configuration),
        MachineModel.AcornA4000 => A4000Functions.HardDiskDevices(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<EmulationMediaDevice> Devices(MachineConfiguration configuration, bool available = false) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.Devices(configuration, available),
        MachineModel.AcornA3000 => A3000Functions.Devices(configuration, available),
        MachineModel.AcornA3010 => A3010Functions.Devices(configuration, available),
        MachineModel.AcornA3020 => A3020Functions.Devices(configuration, available),
        MachineModel.AcornA4000 => A4000Functions.Devices(configuration, available),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static IReadOnlyList<EmulationStorageDeviceSettings> DeviceSettings(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.DeviceSettings(configuration),
        MachineModel.AcornA3000 => A3000Functions.DeviceSettings(configuration),
        MachineModel.AcornA3010 => A3010Functions.DeviceSettings(configuration),
        MachineModel.AcornA3020 => A3020Functions.DeviceSettings(configuration),
        MachineModel.AcornA4000 => A4000Functions.DeviceSettings(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static EmulationStorageSettings DescribeStorage(MachineConfiguration configuration) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.DescribeStorage(configuration),
        MachineModel.AcornA3000 => A3000Functions.DescribeStorage(configuration),
        MachineModel.AcornA3010 => A3010Functions.DescribeStorage(configuration),
        MachineModel.AcornA3020 => A3020Functions.DescribeStorage(configuration),
        MachineModel.AcornA4000 => A4000Functions.DescribeStorage(configuration),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static MachineConfiguration SelectSlots(MachineConfiguration configuration, IReadOnlyList<EmulationMediaSlot> slots) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.SelectSlots(configuration, slots),
        MachineModel.AcornA3000 => A3000Functions.SelectSlots(configuration, slots),
        MachineModel.AcornA3010 => A3010Functions.SelectSlots(configuration, slots),
        MachineModel.AcornA3020 => A3020Functions.SelectSlots(configuration, slots),
        MachineModel.AcornA4000 => A4000Functions.SelectSlots(configuration, slots),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static MachineConfiguration ApplyStorage(MachineConfiguration configuration, EmulationStorageSettings settings) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.ApplyStorage(configuration, settings),
        MachineModel.AcornA3000 => A3000Functions.ApplyStorage(configuration, settings),
        MachineModel.AcornA3010 => A3010Functions.ApplyStorage(configuration, settings),
        MachineModel.AcornA3020 => A3020Functions.ApplyStorage(configuration, settings),
        MachineModel.AcornA4000 => A4000Functions.ApplyStorage(configuration, settings),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static MachineConfiguration ApplyDeviceSettings(MachineConfiguration configuration, IReadOnlyList<EmulationStorageDeviceSettings> settings) => configuration.Model switch
    {
        MachineModel.AcornArchimedes => ArchimedesFunctions.ApplyDeviceSettings(configuration, settings),
        MachineModel.AcornA3000 => A3000Functions.ApplyDeviceSettings(configuration, settings),
        MachineModel.AcornA3010 => A3010Functions.ApplyDeviceSettings(configuration, settings),
        MachineModel.AcornA3020 => A3020Functions.ApplyDeviceSettings(configuration, settings),
        MachineModel.AcornA4000 => A4000Functions.ApplyDeviceSettings(configuration, settings),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
    };

    internal static void CreateHardDisk(string path, long bytes, bool fixedSize, HardDiskPreparation preparation, DiskImageGeometry? geometry) => ArchimedesFunctions.CreateHardDisk(path, bytes, fixedSize, preparation, geometry);
}
