using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.Snoopy.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.Snoopy.Functions;

internal static class SnoopyConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = [];
    internal static SnoopyBoard Create(MachineConfiguration configuration) => new();
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != SnoopyConstants.Model) throw new ArgumentException(nameof(configuration));
    }
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new("Emulation.Nintendo.Model." + SnoopyConstants.Model, []);
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [new(SnoopyConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SettingsDescriptionFunctionsConstants.ResourceCpuModel,
        [new(SnoopyConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SnoopyConstants.Prefix + "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel,
            EmulationSettingsEditor.Information, ModelResourceConstants.SharpSm510, [new(ModelResourceConstants.SharpSm510, ModelResourceConstants.SharpSm510)])])];
    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationFirmwareCandidate>>([]);
    }
}
