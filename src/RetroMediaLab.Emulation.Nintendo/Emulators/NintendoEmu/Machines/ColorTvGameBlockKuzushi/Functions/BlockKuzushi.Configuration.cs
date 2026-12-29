using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using System.Globalization;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions;

internal static partial class BlockKuzushiConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>
    { [Settings.Game] = nameof(M58821PGame.BlockOut), [Settings.Balls] = "3" };
    internal static (M58821PGame Game, int Balls) Read(IReadOnlyDictionary<string, string>? options)
    {
        var gameValue = options?.GetValueOrDefault(Settings.Game) ?? Defaults[Settings.Game];
        var ballsValue = options?.GetValueOrDefault(Settings.Balls) ?? Defaults[Settings.Balls];
        if (!Enum.TryParse<M58821PGame>(gameValue, out var game) || !Enum.IsDefined(game)
            || !int.TryParse(ballsValue, NumberStyles.None, CultureInfo.InvariantCulture, out var balls) || balls is not (3 or 5 or 7))
            throw new ArgumentOutOfRangeException(nameof(options));
        return (game, balls);
    }
    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
        [new(Settings.Prefix + "chip", EmulationMachineTab.Cpu, NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, "Logic"),
        [new(Settings.Prefix + "chip", EmulationMachineTab.Cpu, Settings.Prefix + "chip", NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, "Logic"),
            EmulationSettingsEditor.Information, Settings.HardwareResource, [new(Settings.HardwareResource, Settings.HardwareResource)])])];
    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) => new(MachineConfigurationConstants.ResourcePrefix + Settings.Model, []);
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
