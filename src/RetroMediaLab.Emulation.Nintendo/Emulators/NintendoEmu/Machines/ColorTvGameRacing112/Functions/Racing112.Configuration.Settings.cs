using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;

internal static partial class Racing112Configuration
{
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
        [new(Settings.Prefix + "chip", EmulationMachineTab.Cpu, NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, "Logic"),
        [new(Settings.Prefix + "chip", EmulationMachineTab.Cpu, Settings.Prefix + "chip", NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, "Logic"),
            EmulationSettingsEditor.Information, Settings.HardwareResource, [new(Settings.HardwareResource, Settings.HardwareResource)])])];
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) =>
        new(MachineConfigurationConstants.ResourcePrefix + Settings.Model, []);
    internal static IReadOnlyList<CoreOption> RuntimeOptions(IReadOnlyDictionary<string, string> options) =>
        Defaults.Select(option => new CoreOption(option.Key, option.Key, null, null, option.Value,
            options.GetValueOrDefault(option.Key) ?? option.Value, [], IsVisible: false)).ToArray();

    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != Settings.Model || configuration.EmulatorId != RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants.NintendoEmuConstants.Id)
            throw new ArgumentException(nameof(configuration));
        _ = Read(configuration.Options);
    }
}
