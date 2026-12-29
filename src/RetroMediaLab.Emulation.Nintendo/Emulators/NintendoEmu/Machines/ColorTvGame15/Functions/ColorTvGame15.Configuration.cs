using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Enums;
using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;

internal static partial class ColorTvGame15Configuration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [ConfigurationConstants.Revision] = ConfigurationConstants.Ctg15S,
        [ConfigurationConstants.Game] = ConfigurationConstants.TennisA,
        [ConfigurationConstants.Doubles] = bool.FalseString,
        [ConfigurationConstants.SmallLeftPaddle] = bool.FalseString,
        [ConfigurationConstants.SmallRightPaddle] = bool.FalseString,
        [ConfigurationConstants.FastBall] = bool.FalseString
    };

    internal static ColorTvGame15Settings Read(IReadOnlyDictionary<string, string>? options)
    {
        var revision = Value(ConfigurationConstants.Revision) switch
        {
            ConfigurationConstants.Ctg15S => ColorTvGame15Revision.Ctg15S,
            ConfigurationConstants.Ctg15V => ColorTvGame15Revision.Ctg15V,
            _ => throw new ArgumentOutOfRangeException(nameof(options), ConfigurationConstants.Revision, null)
        };
        var game = Value(ConfigurationConstants.Game) switch
        {
            ConfigurationConstants.TennisA => M5881xGame.TennisA,
            ConfigurationConstants.TennisB => M5881xGame.Tennis,
            ConfigurationConstants.HockeyA => M5881xGame.HockeyA,
            ConfigurationConstants.HockeyB => M5881xGame.Hockey,
            ConfigurationConstants.VolleyballA => M5881xGame.VolleyballA,
            ConfigurationConstants.VolleyballB => M5881xGame.Volleyball,
            ConfigurationConstants.PingPong => M5881xGame.PingPong,
            ConfigurationConstants.Shooting => M5881xGame.Shooting,
            _ => throw new ArgumentOutOfRangeException(nameof(options), ConfigurationConstants.Game, null)
        };
        return new(revision, new(game, Flag(ConfigurationConstants.Doubles), Flag(ConfigurationConstants.SmallLeftPaddle),
            Flag(ConfigurationConstants.SmallRightPaddle), Flag(ConfigurationConstants.FastBall)));

        string Value(string key) => options?.GetValueOrDefault(key) ?? Defaults[key];
        bool Flag(string key) => bool.Parse(Value(key));
    }
}
