using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Enums;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;

internal static partial class Racing112Configuration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Settings.Course] = Settings.Wide,
        [Settings.Speed] = Settings.Medium,
        [Settings.Zigzag] = bool.FalseString,
        [Settings.GuardRail] = bool.FalseString,
        [Settings.BadRoad] = bool.FalseString,
        [Settings.Traffic] = bool.FalseString
    };

    internal static Racing112Settings Read(IReadOnlyDictionary<string, string>? options)
    {
        var course = Value(Settings.Course) switch
        {
            Settings.Wide => Racing112Course.Wide,
            Settings.Narrow => Racing112Course.Narrow,
            Settings.TwoPlayers => Racing112Course.TwoPlayers,
            _ => throw new ArgumentOutOfRangeException(nameof(options), Settings.Course, null)
        };
        var speed = Value(Settings.Speed) switch
        {
            Settings.Low => Racing112Speed.Low,
            Settings.Medium => Racing112Speed.Medium,
            Settings.High => Racing112Speed.High,
            _ => throw new ArgumentOutOfRangeException(nameof(options), Settings.Speed, null)
        };
        return new(course, speed, Flag(Settings.Zigzag), Flag(Settings.GuardRail), Flag(Settings.BadRoad), Flag(Settings.Traffic));
        string Value(string key) => options?.GetValueOrDefault(key) ?? Defaults[key];
        bool Flag(string key) => bool.Parse(Value(key));
    }
}
