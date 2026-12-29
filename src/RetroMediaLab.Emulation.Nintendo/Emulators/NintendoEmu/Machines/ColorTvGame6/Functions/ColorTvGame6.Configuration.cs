using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Enums;
using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Functions;

internal static partial class ColorTvGame6Configuration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [ConfigurationConstants.Revision] = ConfigurationConstants.Ctg6S,
        [ConfigurationConstants.Game] = ConfigurationConstants.Volleyball,
        [ConfigurationConstants.Doubles] = bool.FalseString,
        [ConfigurationConstants.SmallLeftPaddle] = bool.FalseString,
        [ConfigurationConstants.SmallRightPaddle] = bool.FalseString,
        [ConfigurationConstants.FastBall] = bool.FalseString
    };

    internal static ColorTvGame6Settings Read(IReadOnlyDictionary<string, string>? options)
    {
        var revision = Value(ConfigurationConstants.Revision) switch
        {
            ConfigurationConstants.Ctg6S => ColorTvGame6Revision.Ctg6S,
            ConfigurationConstants.Ctg6V => ColorTvGame6Revision.Ctg6V,
            _ => throw new ArgumentOutOfRangeException(nameof(options), ConfigurationConstants.Revision, null)
        };
        var game = Value(ConfigurationConstants.Game) switch
        {
            ConfigurationConstants.Volleyball => M5881xGame.Volleyball,
            ConfigurationConstants.Tennis => M5881xGame.Tennis,
            ConfigurationConstants.Hockey => M5881xGame.Hockey,
            _ => throw new ArgumentOutOfRangeException(nameof(options), ConfigurationConstants.Game, null)
        };
        return new(revision, new(game, Flag(ConfigurationConstants.Doubles), Flag(ConfigurationConstants.SmallLeftPaddle),
            Flag(ConfigurationConstants.SmallRightPaddle), Flag(ConfigurationConstants.FastBall)));

        string Value(string key) => options?.GetValueOrDefault(key) ?? Defaults[key];
        bool Flag(string key) => bool.Parse(Value(key));
    }
}
