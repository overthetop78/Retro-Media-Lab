using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Services;
using NativeModelCatalog = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Dictionaries.ModelCatalog;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Factories;

/// <summary>Raccorde les machines NintendoEmu au cycle de vie, à la vidéo et à l'audio communs de RML.</summary>
internal sealed partial class NintendoEmuMachineFactory : IEmulatorAdapter
{
    public string EmulatorId => NintendoEmuConstants.Id;
    public string EmulatorKey => Emulator.NintendoEmu.ToString();
    public EmulationEmulatorDefinition Definition { get; } = new(NintendoEmuConstants.Id, NintendoEmuConstants.Name,
        NintendoEmuConstants.Description, NativeModelCatalog.All.Keys.ToHashSet(StringComparer.Ordinal));
    private static string AssemblyPath => typeof(NintendoEmuMachineFactory).Assembly.Location;
    public bool SupportsNoContent => true;
    public bool IsDefaultFor(string machineId) => NativeModelCatalog.All.ContainsKey(machineId);
    public bool TryHandleHostCommand(IReadOnlyList<string> arguments, out int exitCode) { exitCode = 0; return false; }
    public ValueTask<EmulationEmulatorInstallation> GetInstallationAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new EmulationEmulatorInstallation(Definition, NintendoEmuConstants.Version) { CanSearchReleases = false });
    }
    public ValueTask<IReadOnlyList<EmulationEmulatorRelease>> FindReleasesAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationEmulatorRelease>>([new(NintendoEmuConstants.Id, NintendoEmuConstants.Name, NintendoEmuConstants.Version, IsRequired: true)]);
    }
    public ValueTask<string> InstallAsync(EmulatorManagementContext context, EmulationEmulatorRelease release, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (release.Id != EmulatorId || release.Version != NintendoEmuConstants.Version) throw new ArgumentException(nameof(release));
        progress?.Report(1);
        return ValueTask.FromResult(AssemblyPath);
    }
    public ValueTask<string?> FindInstalledCorePathAsync(EmulatorManagementContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<string?>(AssemblyPath);
    }
    public IReadOnlyDictionary<string, string> GetDefaultOptions(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).DefaultOptions;
    public IReadOnlyDictionary<string, string> GetRuntimeOptions(MachineConfiguration configuration) => configuration.Options ?? GetDefaultOptions(configuration);
    public IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration, EmulatorManagementContext? context = null) => NativeModelCatalog.Get(configuration.Model).DescribeSettings(configuration);
    public EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).Summarize(configuration);
    public void ValidateConfiguration(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).Validate(configuration);
    public bool SupportsPointer(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).SupportsPointerCapture;
    public bool SupportsPointerCapture(MachineConfiguration configuration) => SupportsPointer(configuration);
    public IReadOnlyList<InputBindingDefinition> GetKeyboardDefinitions(MachineConfiguration configuration) => [];
    public IReadOnlyList<EmulationControllerOutputDefinition> GetControllerOutputs(MachineConfiguration configuration, PeripheralCategory peripheral) => [];
    public IReadOnlyList<FirmwareSlot> GetFirmwareSlots(MachineConfiguration configuration) => NativeModelCatalog.Get(configuration.Model).FirmwareSlots ?? [];
    public void PrepareFirmware(MachineConfiguration configuration, string systemDirectory) { }
    public ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFirmwareFileAsync(MachineConfiguration configuration, string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return NativeModelCatalog.Get(configuration.Model).ScanFirmwareFile?.Invoke(path, cancellationToken)
            ?? FirmwareConfigurationFunctions.ScanFileAsync(configuration, path, this, cancellationToken);
    }
    public IReadOnlySet<string>? GetCartridgeExtensions(MachineConfiguration configuration) => null;
    public IReadOnlyList<EmulationMedia> ResolveConfiguredMedia(MachineConfiguration configuration) => [];
    public EmulationStorageSettings DescribeStorage(MachineConfiguration configuration) => StorageSettingsFunctions.Describe(configuration, this);
    public MachineConfiguration ApplyStorage(MachineConfiguration configuration, EmulationStorageSettings settings) => StorageSettingsFunctions.Apply(configuration, settings);
    public IReadOnlyDictionary<EmulationMediaSlot, bool> MediaActivity(MachineConfiguration configuration, IReadOnlyDictionary<int, bool> ledStates) => new Dictionary<EmulationMediaSlot, bool>();
    public ValueTask<EmulationMedia> PrepareMediaAsync(EmulationMedia media, string conversionDirectory) => ValueTask.FromResult(media);
    public Task<MachineConfiguration> PrepareRuntimeConfigurationAsync(MachineConfiguration configuration, string conversionDirectory) => Task.FromResult(configuration);

    public Machine Create(MachineConfiguration configuration, EmulatorCreationContext context)
    {
        ValidateConfiguration(configuration);
        var id = Guid.NewGuid();
        var core = new EmulatorCore(configuration.Model);
        var transferred = false;
        try
        {
            var machine = new Machine(id, configuration, core, [], Path.Combine(context.SessionsDirectory,
                id.ToString(ConfigurationStoreConstants.MachineIdentifierFormat)), audioOutputFactory: context.AudioOutputFactory,
                saveDirectory: context.SaveDirectoryResolver?.Invoke(configuration), inputMapper: this, runtimePolicy: this);
            transferred = true;
            return machine;
        }
        finally { if (!transferred) core.Dispose(); }
    }
}
