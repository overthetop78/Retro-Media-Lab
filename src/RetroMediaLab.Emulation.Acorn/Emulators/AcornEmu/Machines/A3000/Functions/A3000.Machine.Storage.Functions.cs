using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using System.IO;
using System.Globalization;
using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using A3000DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000DriveConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Functions;

internal static partial class A3000MachineFunctions
{
    internal static bool FloppyConnected(MachineConfiguration configuration, int drive) =>
        drive >= 0 && drive < FloppyDriveCount(configuration)
        && (drive == EmulationMediaSlot.Floppy0.Index
            || bool.Parse(configuration.Options.GetValueOrDefault(StorageConstants.Key(drive, StorageConstants.ConnectedOption), bool.FalseString)));

    internal static bool HardDiskConnected(MachineConfiguration configuration, int unit) =>
        unit >= 0 && unit < HardDiskDriveCount(configuration)
        && bool.Parse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, StorageConstants.ConnectedOption), bool.FalseString));

    private static string DefaultDriveModel(MachineConfiguration configuration)=>IsIntegrated(configuration)?A3000DriveConstants.IntegratedModel:A3000DriveConstants.Model;
    private static string HardDiskInterface(MachineConfiguration configuration)=>IsIntegrated(configuration)?A3000DriveConstants.IdeInterface:A3000DriveConstants.St506Interface;
    private static IReadOnlyList<FloppyDriveModelChoice> DriveModels(MachineConfiguration configuration)=>IsIntegrated(configuration)?(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries.A3000DriveModels.IntegratedFloppies):(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries.A3000DriveModels.Floppies);
    internal static string DriveModel(MachineConfiguration configuration, int drive) =>
        configuration.Options.GetValueOrDefault(StorageConstants.Key(drive, StorageConstants.ModelOption), DefaultDriveModel(configuration)) == DefaultDriveModel(configuration)
            ? DefaultDriveModel(configuration) : throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(configuration));

    internal static IReadOnlyList<EmulationMediaDevice> FloppyDevices(MachineConfiguration configuration) =>
        Enumerable.Range(0, FloppyDriveCount(configuration)).Select(drive => new EmulationMediaDevice(
            new(EmulationMediaCategory.FloppyDrive, drive), EmulationMediaType.Floppy,
            DriveModels(configuration)[0].AcceptedExtensions,
            FloppyOptions: new(DriveModels(configuration), configuration.Folders.Floppies ?? string.Empty,
                string.Empty, CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdfExtensionKey],
                CanCreateBlankMedia: true, CanRedirectWrites: false)
                { SpeedChoices = EmulationDriveSpeedChoices.Standard, CanConfigureWriteProtection = false },
            IsPermanent: drive == EmulationMediaSlot.Floppy0.Index,
            ConfigurationKind: EmulationStorageConfigurationKind.FloppyDrive)).ToArray();

    internal static IReadOnlyList<EmulationMediaDevice> HardDiskDevices(MachineConfiguration configuration) =>
        Enumerable.Range(0, HardDiskDriveCount(configuration)).Select(unit =>
            new EmulationMediaDevice(new(EmulationMediaCategory.HardDisk, unit), EmulationMediaType.HardDisk,
                IsIntegrated(configuration)?A3000DriveConstants.IdeExtensions:StorageConstants.HardDiskExtensions, IsRemovable: false,
                InterfaceChoices: [new(HardDiskInterface(configuration), string.Empty, HardDiskInterface(configuration))],
                HardDiskFormats: IsIntegrated(configuration)?(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries.A3000DriveModels.IdeDisks):(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries.A3000DriveModels.HardDisks),
                ConfigurationKind: EmulationStorageConfigurationKind.HardDiskDrive,
                ConfigurationFields: StorageFunctions.HardDiskFields(configuration, unit))).ToArray();

    internal static IReadOnlyList<EmulationMediaDevice> Devices(MachineConfiguration configuration, bool available = false) =>
        FloppyDevices(configuration).Where(device => available || FloppyConnected(configuration, device.Slot.Index))
        .Concat(HardDiskDevices(configuration).Where(device => available || HardDiskConnected(configuration, device.Slot.Index))).ToArray();

    internal static IReadOnlyList<EmulationStorageDeviceSettings> DeviceSettings(MachineConfiguration configuration) =>
        Enumerable.Range(0, FloppyDriveCount(configuration)).Where(drive => FloppyConnected(configuration, drive))
        .Select(drive => new EmulationStorageDeviceSettings(new(EmulationMediaCategory.FloppyDrive, drive), StorageFunctions.Settings(configuration, drive)))
        .Concat(Enumerable.Range(0, HardDiskDriveCount(configuration)).Where(unit => HardDiskConnected(configuration, unit))
            .Select(unit => new EmulationStorageDeviceSettings(new(EmulationMediaCategory.HardDisk, unit), InterfaceId: HardDiskInterface(configuration),
                Options: StorageFunctions.HardDiskFields(configuration, unit).ToDictionary(field => field.Id, field => field.Value ?? string.Empty, StringComparer.Ordinal))))
        .ToArray();

    internal static EmulationStorageSettings DescribeStorage(MachineConfiguration configuration) =>
        StorageSettingsFunctions.Describe(configuration) with { AvailableDevices = Devices(configuration, true) };

    internal static MachineConfiguration SelectSlots(MachineConfiguration configuration, IReadOnlyList<EmulationMediaSlot> slots)
    {
        var allowed = Devices(configuration, true).Select(device => device.Slot).ToHashSet();
        if (slots.Any(slot => !allowed.Contains(slot)) || slots.Distinct().Count() != slots.Count)
            throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(slots));
        var options = new Dictionary<string, string>(configuration.Options, StringComparer.Ordinal);
        for (var drive = 0; drive < FloppyDriveCount(configuration); drive++)
            options[StorageConstants.Key(drive, StorageConstants.ConnectedOption)] = (drive == EmulationMediaSlot.Floppy0.Index
                || slots.Contains(new(EmulationMediaCategory.FloppyDrive, drive))).ToString();
        for (var unit = 0; unit < A3000BoardConstants.HardDiskDrives; unit++)
            options[StorageConstants.HardDiskKey(unit, StorageConstants.ConnectedOption)] = slots.Contains(new(EmulationMediaCategory.HardDisk, unit)).ToString();
        return configuration with { Options = options };
    }

    internal static MachineConfiguration ApplyStorage(MachineConfiguration configuration, EmulationStorageSettings settings)
    {
        if (!settings.ConfiguredSlots.Contains(EmulationMediaSlot.Floppy0))
            settings = settings with { ConfiguredSlots = settings.ConfiguredSlots.Append(EmulationMediaSlot.Floppy0).ToArray() };
        return StorageSettingsFunctions.Apply(SelectSlots(configuration, settings.ConfiguredSlots), settings);
    }

    internal static MachineConfiguration ApplyDeviceSettings(MachineConfiguration configuration, IReadOnlyList<EmulationStorageDeviceSettings> settings)
    {
        var allowed = Devices(configuration, true).Select(device => device.Slot).ToHashSet();
        var options = new Dictionary<string, string>(configuration.Options, StringComparer.Ordinal);
        foreach (var device in settings)
        {
            if (!allowed.Contains(device.Slot)) throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(settings));
            if (device.Slot.Category == EmulationMediaCategory.FloppyDrive)
            {
                if (device.Floppy is not { } floppy || floppy.Model != DefaultDriveModel(configuration) || !StorageConstants.Speeds.Contains(floppy.Speed)
                    || floppy.Options?.Keys.Any(key => key is not (StorageConstants.MechanicalSoundOption or StorageConstants.SoundVolumeOption)) == true)
                    throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(settings));
                options[StorageConstants.Key(device.Slot.Index, StorageConstants.ModelOption)] = floppy.Model;
                options[StorageConstants.Key(device.Slot.Index, StorageConstants.SpeedOption)] = floppy.Speed;
                foreach (var pair in floppy.Options ?? new Dictionary<string, string>()) options[StorageConstants.Key(device.Slot.Index, pair.Key)] = pair.Value;
            }
            else
            {
                if (device.InterfaceId is not null && device.InterfaceId != HardDiskInterface(configuration)
                    || device.Options?.Keys.Any(key => !StorageConstants.HardDiskOptions.Contains(key, StringComparer.Ordinal)) == true)
                    throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(settings));
                foreach (var pair in device.Options ?? new Dictionary<string, string>()) options[StorageConstants.HardDiskKey(device.Slot.Index, pair.Key)] = pair.Value;
            }
        }
        var result = configuration with { Options = options };
        ValidateStorage(result);
        return result;
    }

    private static void ValidateStorage(MachineConfiguration configuration)
    {
        for (var drive = 0; drive < FloppyDriveCount(configuration); drive++)
        {
            _ = FloppyConnected(configuration, drive);
            var settings = StorageFunctions.Settings(configuration, drive);
            if (!StorageConstants.Speeds.Contains(settings.Speed) || !bool.TryParse(settings.Options![StorageConstants.MechanicalSoundOption], out _))
                throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(configuration));
        }
        for (var unit = 0; unit < A3000BoardConstants.HardDiskDrives; unit++)
        {
            _ = HardDiskConnected(configuration, unit);
            var settings = StorageFunctions.HardDiskSettings(configuration, unit);
            if (settings.ReadLatency is < 0 or > StorageConstants.MaximumLatencyMilliseconds
                || settings.WriteLatency is < 0 or > StorageConstants.MaximumLatencyMilliseconds
                || !StorageConstants.Speeds.Contains(settings.Speed.ToString(CultureInfo.InvariantCulture))
                || !bool.TryParse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, StorageConstants.MechanicalSoundOption), bool.TrueString), out _))
                throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(configuration));
            _ = EmulationMechanicalSoundSettings.ReadVolume(configuration.Options, StorageConstants.HardDiskKey(unit, StorageConstants.SoundVolumeOption));
        }
    }

    internal static void CreateHardDisk(string path, long bytes, bool fixedSize, HardDiskPreparation preparation, DiskImageGeometry? geometry, bool overwrite = false)
    {
        if (geometry is null || geometry.Capacity != bytes || geometry.Cylinders is <= 0 or > A3000DriveConstants.MaximumCylinders
            || geometry.Heads is <= 0 or > A3000DriveConstants.MaximumHeads || geometry.SectorsPerTrack is <= 0 or > A3000DriveConstants.MaximumSectorsPerTrack
            || geometry.SectorSize != A3000DriveConstants.Adfs640SectorBytes || preparation is not (HardDiskPreparation.Blank or HardDiskPreparation.AcornAdfs))
            throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(geometry));
        AcornDiskFunctions.CreateWinchester(path, bytes, fixedSize, preparation, geometry, overwrite);
    }
}
