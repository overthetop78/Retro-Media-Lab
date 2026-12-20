using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using EmulationMechanicalSoundConstants = RetroMediaLab.Emulation.Constants.EmulationMechanicalSoundConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class EmulatorCore
{
    private IEmulationDriveMechanics?[] _floppyMechanics = [];

    private void ConfigureFloppySound(int drive, bool allowSound = true)
    {
        if (_floppyMechanics[drive] is not { } mechanics) return;
        var settings = _floppySettings[drive];
        var enabled = allowSound && _floppyConnected[drive] && settings is { Speed: StorageConstants.DefaultSpeed }
            && bool.Parse(settings.Options?.GetValueOrDefault(StorageConstants.MechanicalSoundOption, bool.TrueString) ?? bool.TrueString);
        mechanics.Configure(Functions.Arm26MachineFunctions.IsModel(_definition.Model) ? EmulationMechanicalSoundConstants.Floppy35 : StoragePresentationConstants.FloppySound,
            EmulationMechanicalSoundSettings.ReadVolume(settings?.Options), enabled);
    }

}
