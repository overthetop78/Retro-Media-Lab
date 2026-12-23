using CommonCoreHostFunctions = RetroMediaLab.Emulation.Commodore.Common.Functions.CoreHostFunctions;
using RetroMediaLab.Emulation;
using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.Emulation.Commodore.Common.Services;

internal sealed class ConfigurationStore
{
    internal string GetDirectory(MachineConfiguration configuration) => EmulationStoragePathFunctions.ConfigurationDirectory(_directory, ((RetroMediaLab.Emulation.Interfaces.IEmulationConfiguration)configuration).MachineId, configuration.Id);

    internal string GetDirectory(Guid id) => Path.GetDirectoryName(EmulationStoragePathFunctions.FindConfigurationFile(_directory, id)) ?? EmulationStoragePathFunctions.ConfigurationDirectory(_directory, id);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = ConfigurationStoreConstants.WriteIndentedJson,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };
    private readonly string _directory;
    private readonly string _pathBase;
    private static readonly SemaphoreSlim SaveGate = new(ConfigurationStoreConstants.InitialWriterCount, ConfigurationStoreConstants.MaximumWriterCount);

    public ConfigurationStore(string directory, string? pathBase = null)
    {
        _directory = Path.GetFullPath(directory);
        _pathBase = Path.GetFullPath(pathBase ?? directory);
    }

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
        FirmwarePaths = configuration.FirmwarePaths?.ToDictionary(pair => pair.Key, pair => StorePath(pair.Value)!, StringComparer.Ordinal),
        InitialDiskPath = StorePath(configuration.InitialDiskPath),
        Floppies = configuration.Floppies?.Select(floppy => floppy with { Path = StorePath(floppy.Path)! }).ToArray(),
        Media = configuration.Media?.Select(media => media with { Path = StorePath(media.Path)! }).ToArray()
    };

    private MachineConfiguration ResolvePaths(MachineConfiguration configuration) => configuration with
    {
        FirmwarePaths = configuration.FirmwarePaths?.ToDictionary(pair => pair.Key, pair => ResolvePath(pair.Value)!, StringComparer.Ordinal),
        InitialDiskPath = EmulationSdk.ConfigurationFiles.MediaExists(ResolvePath(configuration.InitialDiskPath))
            ? ResolvePath(configuration.InitialDiskPath) : null,
        Floppies = configuration.Floppies?.Select(floppy => floppy with { Path = ResolvePath(floppy.Path)! })
            .Where(floppy => EmulationSdk.ConfigurationFiles.MediaExists(floppy.Path)).ToArray(),
        Media = configuration.Media?.Select(media => media with { Path = ResolvePath(media.Path)! }).Where(media => EmulationSdk.ConfigurationFiles.MediaExists(media.Path)).ToArray()
    };

    private string? StorePath(string? path)
        => CommonCoreHostFunctions.ConfigurationFiles.StorePath(string.IsNullOrWhiteSpace(path) ? null : path, _pathBase);

    private string? ResolvePath(string? path)
        => CommonCoreHostFunctions.ConfigurationFiles.ResolvePath(string.IsNullOrWhiteSpace(path) ? null : path, _pathBase);
}
