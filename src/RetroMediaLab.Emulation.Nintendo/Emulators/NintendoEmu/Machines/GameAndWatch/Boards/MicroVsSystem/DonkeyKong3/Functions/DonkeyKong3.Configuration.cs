using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKong3.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKong3.Functions;

internal static class DonkeyKong3Configuration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = [];
    internal static DonkeyKong3Board Create(MachineConfiguration configuration) => new();
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != DonkeyKong3Constants.Model) throw new ArgumentException(nameof(configuration));
    }
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new("Emulation.Nintendo.Model." + DonkeyKong3Constants.Model, []);
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [new(DonkeyKong3Constants.Prefix + "cpu", EmulationMachineTab.Cpu, SettingsDescriptionFunctionsConstants.ResourceCpuModel,
        [new(DonkeyKong3Constants.Prefix + "cpu", EmulationMachineTab.Cpu, DonkeyKong3Constants.Prefix + "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel,
            EmulationSettingsEditor.Information, ModelResourceConstants.SharpSm510, [new(ModelResourceConstants.SharpSm510, ModelResourceConstants.SharpSm510)])])];
    internal static ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<EmulationFirmwareCandidate>>([]);
    }
}
