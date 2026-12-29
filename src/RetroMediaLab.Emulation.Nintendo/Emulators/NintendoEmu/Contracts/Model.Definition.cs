using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Contracts;

/// <summary>Métadonnées disponibles avant l'allumage et constructeur de l'assemblage sélectionné.</summary>
internal sealed record NintendoEmuModelDefinition(
    string Model,
    double FramesPerSecond,
    int SampleRate,
    bool SupportsPointerCapture,
    int InputGroupCount,
    IReadOnlyDictionary<string, string> DefaultOptions,
    Func<MachineConfiguration, IReadOnlyList<EmulationSettingsBlock>> DescribeSettings,
    Func<MachineConfiguration, EmulationConfigurationSummary> Summarize,
    Action<MachineConfiguration> Validate,
    Func<MachineConfiguration, MachineConfiguration> PrepareInput,
    Func<EmulationInputSnapshot, MachineConfiguration, EmulationInputSnapshot> MapInput,
    Func<MachineConfiguration, INintendoMachine> Create,
    IReadOnlyList<FirmwareSlot>? FirmwareSlots = null,
    Func<string, CancellationToken, ValueTask<IReadOnlyList<EmulationFirmwareCandidate>>>? ScanFirmwareFile = null);
