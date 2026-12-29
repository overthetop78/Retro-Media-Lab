using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;

internal static partial class ColorTvGame15Configuration
{
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration)
    {
        var options = configuration.Options;
        const string chipBlock = ConfigurationConstants.Prefix + "chip";
        return [new(chipBlock, EmulationMachineTab.Cpu, ConfigurationConstants.ResourceRevision,
        [
            new(ConfigurationConstants.Revision, EmulationMachineTab.Cpu, chipBlock, ConfigurationConstants.ResourceRevision,
                EmulationSettingsEditor.Selection, Value(ConfigurationConstants.Revision),
                [new(ConfigurationConstants.Ctg15S, ConfigurationConstants.ResourcePrefix + "Ctg15S"),
                 new(ConfigurationConstants.Ctg15V, ConfigurationConstants.ResourcePrefix + "Ctg15V")],
                RequiresRestart: true, UseRadioButtons: true)
        ])];

        string Value(string key) => options?.GetValueOrDefault(key) ?? Defaults[key];
    }

    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) =>
        new(MachineConfigurationConstants.ResourcePrefix + ConfigurationConstants.Model, []);

    internal static IReadOnlyList<CoreOption> RuntimeOptions(IReadOnlyDictionary<string, string> options) =>
        Defaults.Select(option => new CoreOption(option.Key, option.Key, null, null, option.Value,
            options.GetValueOrDefault(option.Key) ?? option.Value, [], IsVisible: false,
            RequiresRestart: option.Key == ConfigurationConstants.Revision)).ToArray();

    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != ConfigurationConstants.Model || configuration.EmulatorId != RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants.NintendoEmuConstants.Id)
            throw new ArgumentException(nameof(configuration));
        _ = Read(configuration.Options);
    }
}
