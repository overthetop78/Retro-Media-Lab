using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Functions;

internal static class JudgeConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = [];
    internal static JudgeBoard Create(MachineConfiguration configuration) => new();
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != JudgeConstants.Model) throw new ArgumentException(nameof(configuration));
    }
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new("Emulation.Nintendo.Model." + JudgeConstants.Model, []);
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [new(JudgeConstants.Prefix + "cpu", EmulationMachineTab.Cpu, SettingsDescriptionFunctionsConstants.ResourceCpuModel,
        [new(JudgeConstants.Prefix + "cpu", EmulationMachineTab.Cpu, JudgeConstants.Prefix + "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel,
            EmulationSettingsEditor.Information, ModelResourceConstants.SharpSm5A, [new(ModelResourceConstants.SharpSm5A, ModelResourceConstants.SharpSm5A)])])];
    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationFirmwareCandidate>>([]);
    }
}
