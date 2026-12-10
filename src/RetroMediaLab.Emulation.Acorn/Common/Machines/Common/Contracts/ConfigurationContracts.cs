using System.Text.Json.Serialization;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Contracts;



public sealed record FolderConfiguration(string? Shared = null, string? Floppies = null, string? States = null, string? Captures = null);

public sealed record MachineConfiguration : IEmulationConfiguration
{
    [JsonConstructor]
    public MachineConfiguration(int schemaVersion, Guid id, MachineModel model, Emulator core,
        IReadOnlyList<FirmwareConfiguration> firmwares, IReadOnlyList<MediaConfiguration> media,
        IReadOnlyDictionary<string, string> options, InputConfiguration input, bool audioEnabled,
        FolderConfiguration folders)
        : this(model, firmwares, media, options, input, id, schemaVersion, audioEnabled, folders, core) { }

    public MachineConfiguration(MachineModel model, IReadOnlyList<FirmwareConfiguration>? firmwares = null,
        IReadOnlyList<MediaConfiguration>? media = null, IReadOnlyDictionary<string, string>? options = null,
        InputConfiguration? input = null, Guid id = default,
        int schemaVersion = ConfigurationStoreConstants.CurrentSchemaVersion, bool audioEnabled = true,
        FolderConfiguration? folders = null, Emulator? core = null)
    {
        Core = core ?? ConfigurationFunctions.DefaultEmulator(model);
        Model = model;
        Firmwares = firmwares?.ToArray() ?? [];
        Media = media?.ToArray() ?? [];
        var selectedOptions = options is null ? new Dictionary<string, string>(StringComparer.Ordinal) : new Dictionary<string, string>(options, StringComparer.Ordinal);
        Options = selectedOptions;
        Input = input ?? new InputConfiguration();
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        SchemaVersion = schemaVersion;
        AudioEnabled = audioEnabled;
        Folders = folders ?? new FolderConfiguration();
        // La variante est résolue avant de choisir ses valeurs initiales ; le contrat reçoit toutes les données disponibles.
        if (Enum.IsDefined(Core) && Core != Emulator.None && new Engine().Adapter(Core) is IEmulatorConfigurationOptions modelOptions)
            Model = modelOptions.ResolveModel(this);
        if (Enum.IsDefined(Core) && Core != Emulator.None && !EmulatorCatalog.Get(Core).MachineIds.Contains(Model.ToString()))
            Core = ConfigurationFunctions.DefaultEmulator(Model);
        if (Core != Emulator.None && new Engine().Adapter(Core) is IEmulatorConfigurationOptions defaults)
            foreach (var option in defaults.GetDefaultOptions(this)) selectedOptions.TryAdd(option.Key, option.Value);
        ConfigurationFunctions.Validate(this);
    }

    public string ModuleId => MachineConfigurationConstants.ModuleId;
    public int SchemaVersion { get; init; }
    public Guid Id { get; init; }
    public MachineModel Model { get; }
    public string MachineId => Model.ToString();
    public MachineFamily Family => SystemModelCatalog.IsSystem(Model) ? MachineFamily.AcornSystem
        : Model == MachineModel.AcornAtom ? MachineFamily.AcornAtom
        : Model == MachineModel.AcornElectron ? MachineFamily.AcornElectron
        : Model is MachineModel.AcornArchimedes or MachineModel.AcornA3000 or MachineModel.AcornA3010 or MachineModel.AcornA3020 or MachineModel.AcornA4000 ? MachineFamily.Archimedes : MachineFamily.BbcMicro;
    public Emulator Core { get; init; }
    public IReadOnlyList<FirmwareConfiguration> Firmwares { get; init; }
    public IReadOnlyList<MediaConfiguration> Media { get; init; }
    public IReadOnlyDictionary<string, string> Options { get; init; }
    public InputConfiguration Input { get; init; }
    public bool AudioEnabled { get; init; }
    public FolderConfiguration Folders { get; init; }
}
