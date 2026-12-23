using System.IO;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.VideoPresentation.Constants;
using RetroMediaLab.VideoPresentation.Services;

namespace RetroMediaLab.App.Services.Emulation;

internal static class EmulationVideoPresentationProfiles
{
    internal static VideoPresentationProfileStore Store { get; } =
        new(StoragePaths.EmulationDirectory, new MachineConfigurationProfileFiles(MachineConfigurationProfileFiles.VideoSection),
            profilePath: MachineConfigurationProfileFiles.ConfigurationPath);
}
