using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using EmulationMechanicalSoundConstants = RetroMediaLab.Emulation.Constants.EmulationMechanicalSoundConstants;
using System.Globalization;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;
using WinchesterFormats = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Dictionaries.HardDiskFormats;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Unités Winchester optionnelles et paramètres persistants transmis par les contrats de stockage communs.</summary>
internal static partial class StorageFunctions
{
    internal static bool HardDiskConnected(MachineConfiguration configuration, int unit) => Arm26MachineFunctions.IsModel(configuration) ? Arm26MachineFunctions.HardDiskConnected(configuration, unit) : !MasterFunctions.IsEt(configuration) && !MasterFunctions.IsCompact(configuration) && ( configuration.Options.TryGetValue(StorageConstants.HardDiskKey(unit, StorageConstants.ConnectedOption), out var value) ? bool.Parse(value) : configuration.Media.Any(media => media.Slot == new EmulationMediaSlot(EmulationMediaCategory.HardDisk, unit)));
    internal static bool HasWinchester(MachineConfiguration configuration) => Enumerable.Range(0, StorageConstants.HardDiskCount).Any(unit => HardDiskConnected(configuration, unit));
    internal static bool NeedsDiskRom(MachineConfiguration configuration) => HasInterface(configuration) || HasWinchester(configuration);

    internal static (bool Protected, int ReadLatency, int WriteLatency, int Speed) HardDiskSettings(MachineConfiguration configuration, int unit)
    {
        int Number(string name, int fallback) => int.TryParse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, name), fallback.ToString(CultureInfo.InvariantCulture)), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        bool Flag(string name) => bool.TryParse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, name), bool.FalseString), out var flag) ? flag : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        return (Flag(StorageConstants.ProtectedOption), Number(StorageConstants.ReadLatencyOption, StorageConstants.DefaultHardDiskLatencyMilliseconds), Number(StorageConstants.WriteLatencyOption, StorageConstants.DefaultHardDiskLatencyMilliseconds), Number(StorageConstants.SpeedOption, StorageConstants.DefaultSpeedPercent));
    }

    internal static IReadOnlyList<EmulationMediaDevice> HardDiskDevices(MachineConfiguration configuration) => MasterFunctions.IsEt(configuration) || MasterFunctions.IsCompact(configuration) ? [] : Enumerable.Range(0, StorageConstants.HardDiskCount).Select(unit => new EmulationMediaDevice(new(EmulationMediaCategory.HardDisk, unit), EmulationMediaType.HardDisk, StorageConstants.HardDiskExtensions,
        IsRemovable: false, InterfaceChoices: [new(StorageConstants.ScsiInterface, string.Empty, StorageConstants.ScsiDisplay)], HardDiskFormats: WinchesterFormats.All,
        ConfigurationKind: EmulationStorageConfigurationKind.HardDiskDrive, ConfigurationFields: HardDiskFields(configuration, unit))).ToArray();

    internal static IReadOnlyList<EmulationSettingsField> HardDiskFields(MachineConfiguration configuration, int unit)
    {
        var settings = HardDiskSettings(configuration, unit);
        EmulationSettingsField Flag(string id, string key, bool value) => new(id, EmulationMachineTab.Storage, StoragePresentationConstants.BehaviorGroup, key, EmulationSettingsEditor.Toggle, value.ToString(), EnabledValue: bool.TrueString, DisabledValue: bool.FalseString, RequiresRestart: id != StorageConstants.MechanicalSoundOption);
        EmulationSettingsField Delay(string id, string key, int value) => new(id, EmulationMachineTab.Storage, StoragePresentationConstants.BehaviorGroup, key, EmulationSettingsEditor.Slider, value.ToString(CultureInfo.InvariantCulture), StoragePresentationConstants.LatencyPresets.Select(preset => new EmulationSettingsChoice(preset.ToString(CultureInfo.InvariantCulture), string.Empty, preset.ToString(CultureInfo.InvariantCulture))).ToArray(), RequiresRestart: true, NumericRange: new(0, StorageConstants.MaximumLatencyMilliseconds, 1, StorageConstants.MillisecondsSuffix, IsVertical: true));
        return
        [
            new(StorageConstants.SpeedOption, EmulationMachineTab.Storage, StoragePresentationConstants.BehaviorGroup, StorageConstants.SpeedResource, EmulationSettingsEditor.Selection, settings.Speed.ToString(CultureInfo.InvariantCulture), StorageConstants.Speeds.Select(speed => speed == StorageConstants.MaximumSpeed ? new EmulationSettingsChoice(speed, StorageConstants.MaximumSpeedResource) : new(speed, string.Empty, speed + StorageConstants.PercentSuffix)).ToArray(), RequiresRestart: true, UseRadioButtons: true),
            .. (Arm26MachineFunctions.IsModel(configuration)
                ? new[] { Delay(StorageConstants.ReadLatencyOption, StorageConstants.ReadLatencyResource, settings.ReadLatency), Delay(StorageConstants.WriteLatencyOption, StorageConstants.WriteLatencyResource, settings.WriteLatency) }
                : []),
            Flag(StorageConstants.ProtectedOption, StorageConstants.ProtectionResource, settings.Protected),
            Flag(StorageConstants.MechanicalSoundOption, StorageConstants.SoundResource, bool.Parse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, StorageConstants.MechanicalSoundOption), bool.TrueString))), SoundVolumeField(configuration, unit, true) with { BlockId = StoragePresentationConstants.BehaviorGroup }
        ];
    }

    internal static IReadOnlyList<EmulationStorageDeviceSettings> DescribeHardDiskSettings(MachineConfiguration configuration) => Enumerable.Range(0, StorageConstants.HardDiskCount).Where(unit => HardDiskConnected(configuration, unit)).Select(unit => new EmulationStorageDeviceSettings(new(EmulationMediaCategory.HardDisk, unit), InterfaceId: StorageConstants.ScsiInterface,
        Options: HardDiskFields(configuration, unit).ToDictionary(field => field.Id, field => field.Value ?? string.Empty, StringComparer.Ordinal))).ToArray();

    private static MachineConfiguration SelectHardDiskSlots(MachineConfiguration configuration, IReadOnlyList<EmulationMediaSlot> slots)
    {
        var options = new Dictionary<string, string>(configuration.Options, StringComparer.Ordinal);
        for (var unit = 0; unit < StorageConstants.HardDiskCount; unit++) options[StorageConstants.HardDiskKey(unit, StorageConstants.ConnectedOption)] = slots.Contains(new(EmulationMediaCategory.HardDisk, unit)).ToString();
        return configuration with { Options = options };
    }

    private static MachineConfiguration ApplyHardDiskSettings(MachineConfiguration configuration, IReadOnlyList<EmulationStorageDeviceSettings> settings)
    {
        var options = new Dictionary<string, string>(configuration.Options, StringComparer.Ordinal);
        foreach (var entry in settings.Where(entry => entry.Slot.Category == EmulationMediaCategory.HardDisk))
        {
            if (entry.Slot.Index is < 0 or >= StorageConstants.HardDiskCount || entry.InterfaceId is not null && !entry.InterfaceId.Equals(StorageConstants.ScsiInterface, StringComparison.OrdinalIgnoreCase) || entry.Options?.Keys.Any(key => !StorageConstants.HardDiskOptions.Contains(key, StringComparer.Ordinal)) == true) throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(settings));
            options.Remove(StorageConstants.HardDiskKey(entry.Slot.Index, StorageConstants.RedirectOption));
            options.Remove(StorageConstants.HardDiskKey(entry.Slot.Index, StorageConstants.SoundProfileOption));
            options[StorageConstants.HardDiskKey(entry.Slot.Index, StorageConstants.InterfaceOption)] = StorageConstants.ScsiInterface;
            foreach (var pair in entry.Options ?? new Dictionary<string, string>()) options[StorageConstants.HardDiskKey(entry.Slot.Index, pair.Key)] = pair.Value;
        }
        var result = configuration with { Options = options }; ValidateHardDisks(result); return result;
    }

    private static void ValidateHardDisks(MachineConfiguration configuration)
    {
        for (var unit = 0; unit < StorageConstants.HardDiskCount; unit++)
        {
            _ = EmulationMechanicalSoundSettings.ReadVolume(configuration.Options, StorageConstants.HardDiskKey(unit, StorageConstants.SoundVolumeOption));
            _ = HardDiskConnected(configuration, unit); var settings = HardDiskSettings(configuration, unit);
            if (!bool.TryParse(configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, StorageConstants.MechanicalSoundOption), bool.TrueString), out _)) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
            if (settings.ReadLatency is < 0 or > StorageConstants.MaximumLatencyMilliseconds || settings.WriteLatency is < 0 or > StorageConstants.MaximumLatencyMilliseconds || !StorageConstants.Speeds.Contains(settings.Speed.ToString(CultureInfo.InvariantCulture)) || !configuration.Options.GetValueOrDefault(StorageConstants.HardDiskKey(unit, StorageConstants.InterfaceOption), StorageConstants.ScsiInterface).Equals(StorageConstants.ScsiInterface, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        }
    }
}
