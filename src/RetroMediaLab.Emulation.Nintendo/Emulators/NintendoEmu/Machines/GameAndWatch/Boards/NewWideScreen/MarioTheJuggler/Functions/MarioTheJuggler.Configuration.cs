using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler.Functions;

internal static class MarioTheJugglerConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = [];
    internal static MarioTheJugglerBoard Create(MachineConfiguration configuration) => new();
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != MarioTheJugglerConstants.Model) throw new ArgumentException(nameof(configuration));
    }
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new("Emulation.Nintendo.Model." + MarioTheJugglerConstants.Model, []);
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [new(MarioTheJugglerConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SettingsDescriptionFunctionsConstants.ResourceCpuModel,
        [new(MarioTheJugglerConstants.Prefix + "cpu", EmulationMachineTab.Cpu, MarioTheJugglerConstants.Prefix + "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel,
            EmulationSettingsEditor.Information, ModelResourceConstants.SharpSm511, [new(ModelResourceConstants.SharpSm511, ModelResourceConstants.SharpSm511)])])];
    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationFirmwareCandidate>>([]);
    }
}
