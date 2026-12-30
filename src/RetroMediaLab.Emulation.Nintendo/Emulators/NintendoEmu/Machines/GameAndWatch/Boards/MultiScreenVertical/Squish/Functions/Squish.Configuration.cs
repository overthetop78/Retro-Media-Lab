using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Functions;

internal static class SquishConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = [];
    internal static SquishBoard Create(MachineConfiguration configuration) => new();
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != SquishConstants.Model) throw new ArgumentException(nameof(configuration));
    }
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new("Emulation.Nintendo.Model." + SquishConstants.Model, []);
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [new(SquishConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SettingsDescriptionFunctionsConstants.ResourceCpuModel,
        [new(SquishConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SquishConstants.Prefix + "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel,
            EmulationSettingsEditor.Information, ModelResourceConstants.SharpSm510, [new(ModelResourceConstants.SharpSm510, ModelResourceConstants.SharpSm510)])])];
    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationFirmwareCandidate>>([]);
    }
}
