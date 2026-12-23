using CommonCoreHostFunctions = RetroMediaLab.Emulation.Wenquxing.Common.Functions.CoreHostFunctions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Functions;
using RetroMediaLab.Emulation.Wenquxing.Common.Constants;
using RetroMediaLab.Emulation.Wenquxing.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Wenquxing.Common.Machines.Common.Functions;
using System.IO;

namespace RetroMediaLab.Emulation.Wenquxing.Common.Services;

internal sealed class ConfigurationStore
{
    internal string GetDirectory(MachineConfiguration configuration) => EmulationStoragePathFunctions.ConfigurationDirectory(_directory, ((RetroMediaLab.Emulation.Interfaces.IEmulationConfiguration)configuration).MachineId, configuration.Id);

    internal string GetDirectory(Guid id) => Path.GetDirectoryName(EmulationStoragePathFunctions.FindConfigurationFile(_directory, id)) ?? EmulationStoragePathFunctions.ConfigurationDirectory(_directory, id);

    private readonly string _directory;
    private readonly string _pathBase;
    private static readonly SemaphoreSlim SaveGate = new(ConfigurationStoreConstants.InitialWriterCount, ConfigurationStoreConstants.MaximumWriterCount);

    public ConfigurationStore(string directory, string? pathBase = null)
    {
        _directory = Path.GetFullPath(string.IsNullOrWhiteSpace(directory) ? throw new ArgumentException(nameof(directory)) : directory);
        _pathBase = Path.GetFullPath(pathBase ?? directory);
    }

    public Task<IReadOnlyList<MachineConfiguration>> LoadAllAsync(CancellationToken cancellationToken = default)
        => CommonCoreHostFunctions.ConfigurationFiles.ReadDocumentsAsync(_directory, ConfigurationPaths,
            static root => ConfigurationStoreFunctions.Deserialize(root),
            document => ConfigurationStoreFunctions.FromDocument(document, _pathBase), cancellationToken);

    public async Task SaveAsync(MachineConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ConfigurationFunctions.Validate(configuration);
        await CommonCoreHostFunctions.ConfigurationFiles.WithSaveGateAsync(SaveGate, () =>
        {
            var document = ConfigurationStoreFunctions.ToDocument(configuration, _pathBase);
            var machineDirectory = GetDirectory(configuration);
            return ConfigurationStoreFunctions.WriteDocumentAtomicallyAsync(Path.Combine(machineDirectory, ConfigurationStoreConstants.MachineFileName), document, cancellationToken);
        }, cancellationToken).ConfigureAwait(false);
    }

    public void Delete(Guid id)
    {
        if (id == Guid.Empty) throw new ArgumentException(nameof(id));
        CommonCoreHostFunctions.ConfigurationFiles.DeleteDirectoryIfExists(GetDirectory(id), ConfigurationStoreConstants.RecursiveDirectoryDelete);
    }

    private IEnumerable<string> ConfigurationPaths() => CommonCoreHostFunctions.ConfigurationFiles.EnumerateDocumentPaths(_directory, ConfigurationStoreConstants.MachineFileName);
}
