using CommonCoreHostFunctions = RetroMediaLab.Emulation.Nec.Common.Functions.CoreHostFunctions;
using RetroMediaLab.Emulation;
using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.Emulation.Nec.Common.Services;

internal sealed class ConfigurationStore
{
    internal string GetDirectory(MachineConfiguration configuration) => EmulationStoragePathFunctions.ConfigurationDirectory(_directory, ((RetroMediaLab.Emulation.Interfaces.IEmulationConfiguration)configuration).MachineId, configuration.Id);

    internal string GetDirectory(Guid id) => Path.GetDirectoryName(EmulationStoragePathFunctions.FindConfigurationFile(_directory, id)) ?? EmulationStoragePathFunctions.ConfigurationDirectory(_directory, id);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = ConfigurationStoreConstants.WriteIndentedJson
    };
    private readonly string _directory;
    private readonly string _pathBase;
    private static readonly SemaphoreSlim SaveGate = new(ConfigurationStoreConstants.InitialWriterCount, ConfigurationStoreConstants.MaximumWriterCount);

    public ConfigurationStore(string directory, string? pathBase = null)
    {
        _directory = Path.GetFullPath(directory);
        _pathBase = Path.GetFullPath(pathBase ?? directory);
    }

    public string MemoryDirectory(MachineConfiguration configuration) => Path.Combine(GetDirectory(configuration), ConfigurationStoreConstants.MemoryDirectoryName);

    public Task<IReadOnlyList<MachineConfiguration>> LoadAllAsync(CancellationToken cancellationToken = default)
        => CommonCoreHostFunctions.ConfigurationFiles.ReadDocumentsAsync(_directory, ConfigurationStoreConstants.MachineFileName,
            static json => JsonSerializer.Deserialize<MachineConfiguration>(json, JsonOptions),
            static value => value.SchemaVersion == ConfigurationStoreConstants.CurrentSchemaVersion,
            value => ResolvePaths(value.EnsureId()), cancellationToken);

    public Task SaveAsync(MachineConfiguration configuration, CancellationToken cancellationToken = default)
        => CommonCoreHostFunctions.ConfigurationFiles.WriteDocumentAsync(SaveGate, Path.GetDirectoryName(GetDirectory(configuration))!, configuration,
            static value => value.EnsureId() with { SchemaVersion = ConfigurationStoreConstants.CurrentSchemaVersion },
            static value => value.Id, StorePaths, JsonOptions, cancellationToken);

    public void Delete(Guid id) => CommonCoreHostFunctions.ConfigurationFiles.DeleteDirectoryIfExists(GetDirectory(id), ConfigurationStoreConstants.RecursiveDirectoryDelete);

    private MachineConfiguration StorePaths(MachineConfiguration configuration) => configuration with
    {
        Media = configuration.Media?.Select(media => media with { Path = StorePath(media.Path)! }).ToArray(),
        FirmwarePath = StorePath(configuration.FirmwarePath),
        FirmwarePaths = configuration.FirmwarePaths?.ToDictionary(item => item.Key, item => StorePath(item.Value)!, StringComparer.Ordinal)
    };

    private MachineConfiguration ResolvePaths(MachineConfiguration configuration) => configuration with
    {
        Media = configuration.Media?.Select(media => media with { Path = ResolvePath(media.Path)! }).Where(media => EmulationSdk.ConfigurationFiles.MediaExists(media.Path)).ToArray(),
        FirmwarePath = ResolvePath(configuration.FirmwarePath),
        FirmwarePaths = configuration.FirmwarePaths?.ToDictionary(item => item.Key, item => ResolvePath(item.Value)!, StringComparer.Ordinal)
    };

    private string? StorePath(string? path)
        => CommonCoreHostFunctions.ConfigurationFiles.StorePath(string.IsNullOrWhiteSpace(path) ? null : path, _pathBase);

    private string? ResolvePath(string? path)
        => CommonCoreHostFunctions.ConfigurationFiles.ResolvePath(string.IsNullOrWhiteSpace(path) ? null : path, _pathBase);
}
