using System.IO;
using System.Text.Json;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.AudioPresentation.Services;
using RetroMediaLab.VideoPresentation.Services;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.App.Services.Emulation;

/// <summary>Conserve les profils hôtes dans les sections du document de configuration déjà existant.</summary>
internal sealed class MachineConfigurationProfileFiles(string section) : IAudioProfileFiles, IVideoProfileFiles
{
    internal const string AudioSection = "audio";
    internal const string VideoSection = "video";

    internal static string ConfigurationPath(string module, Guid id) =>
        EmulationStoragePathFunctions.FindConfigurationFile(
            EmulationStoragePathFunctions.ModuleDirectory(StoragePaths.DataDirectory, module), id) ?? string.Empty;

    public bool Exists(string path) => path.Length != 0
        && EmulationSdk.ConfigurationFiles.ReadPresentationSection(path, section) is not null;

    public string Read(string path) =>
        EmulationSdk.ConfigurationFiles.ReadPresentationSection(path, section)?.GetRawText()
        ?? throw new InvalidDataException(path);

    public void WriteAtomically(string path, Action<Stream> write)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        using var stream = new MemoryStream();
        write(stream);
        stream.Position = 0;
        using var document = JsonDocument.Parse(stream);
        EmulationSdk.ConfigurationFiles.WritePresentationSection(path, section, document.RootElement);
    }

    public void Delete(string path)
    {
        if (path.Length != 0 && File.Exists(path))
            EmulationSdk.ConfigurationFiles.WritePresentationSection(path, section, null);
    }

}
