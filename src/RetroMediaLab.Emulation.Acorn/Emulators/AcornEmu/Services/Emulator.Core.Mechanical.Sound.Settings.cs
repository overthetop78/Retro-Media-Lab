using System.Globalization;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using EmulationMechanicalSoundConstants = RetroMediaLab.Emulation.Constants.EmulationMechanicalSoundConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class EmulatorCore
{
    private IEnumerable<CoreOption> MechanicalSoundOptions()
    {
        foreach (var option in SoundOptions(EmulationTapeSettingsConstants.Sound, EmulationTapeSettings.Prefix + EmulationMechanicalSoundConstants.VolumeOption,
            _tapeSettings.MechanicalSound.ToString(), _tapeSettings.MechanicalVolumePercent)) yield return option;
        for (var index = 0; index < _floppySettings.Length; index++)
        {
            if (!_floppyConnected[index]) continue;
            foreach (var option in SoundOptions(StorageConstants.Key(index, StorageConstants.MechanicalSoundOption), StorageConstants.Key(index, StorageConstants.SoundVolumeOption),
                _floppySettings[index]?.Options?.GetValueOrDefault(StorageConstants.MechanicalSoundOption, bool.TrueString) ?? bool.TrueString,
                EmulationMechanicalSoundSettings.ReadVolume(_floppySettings[index]?.Options))) yield return option;
        }
        for (var index = 0; index < _hardDiskSettings.Length; index++)
        {
            if (!_hardDiskConnected[index]) continue;
            foreach (var option in SoundOptions(StorageConstants.HardDiskKey(index, StorageConstants.MechanicalSoundOption), StorageConstants.HardDiskKey(index, StorageConstants.SoundVolumeOption),
                _hardDiskSoundEnabled[index].ToString(), _hardDiskSoundVolume[index])) yield return option;
        }
    }

    private static IEnumerable<CoreOption> SoundOptions(string enabledKey, string volumeKey, string enabled, int volume)
    {
        yield return new(enabledKey, StorageConstants.SoundResource, null, null, bool.TrueString, enabled, [],
            IsVisible: false, ResourceKey: StorageConstants.SoundResource, Tab: EmulationMachineTab.Storage);
        yield return new(volumeKey, SettingsConstants.ResourceAudioVolume, null, null,
            EmulationMechanicalSoundConstants.DefaultVolumePercent.ToString(CultureInfo.InvariantCulture), volume.ToString(CultureInfo.InvariantCulture), [],
            IsVisible: false, ResourceKey: SettingsConstants.ResourceAudioVolume, Tab: EmulationMachineTab.Storage);
    }

    /// <summary>Applique les seuls réglages sonores du lecteur sans toucher au matériel de la machine.</summary>
    private bool ApplyMechanicalSoundOption(string key, string value)
    {
        if (!StorageFunctions.TryGetMechanicalSoundOption(key, out var hardDisk, out var index, out var option)) return false;
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { [option] = value };
        if (option == StorageConstants.SoundVolumeOption) _ = EmulationMechanicalSoundSettings.ReadVolume(values);
        else if (option == StorageConstants.MechanicalSoundOption) _ = bool.Parse(value);
        if (hardDisk)
        {
            if (option == StorageConstants.SoundVolumeOption) _hardDiskSoundVolume[index] = int.Parse(value, CultureInfo.InvariantCulture);
            else if (option == StorageConstants.MechanicalSoundOption) _hardDiskSoundEnabled[index] = bool.Parse(value);
            ConfigureHardDiskSound(index);
        }
        else if (_floppySettings[index] is { } settings)
        {
            var options = new Dictionary<string, string>(settings.Options ?? new Dictionary<string, string>(), StringComparer.Ordinal) { [option] = value };
            _floppySettings[index] = settings with { Options = options };
            ConfigureFloppySound(index);
        }
        _runtimeOptions[key] = value;
        return true;
    }
}
