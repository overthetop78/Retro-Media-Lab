using System.IO;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.AudioPresentation.Services;

namespace RetroMediaLab.App.Services.Emulation;

internal static class EmulationAudioPresentationProfiles
{
    internal static AudioPresentationProfileStore Store { get; } =
        new(StoragePaths.EmulationDirectory, new MachineConfigurationProfileFiles(MachineConfigurationProfileFiles.AudioSection),
            profilePath: MachineConfigurationProfileFiles.ConfigurationPath);
}
