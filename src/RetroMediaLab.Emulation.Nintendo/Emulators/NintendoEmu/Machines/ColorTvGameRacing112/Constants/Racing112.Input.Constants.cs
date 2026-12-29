namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants;

internal static class Racing112InputConstants
{
    internal const string Up = "Up";
    internal const string Down = "Down";
    internal const string AnalogAxis = "steering-axis";
    internal const string Reset = "Start";
    internal const string NextCourse = "NextCourse";
    internal const string NextSpeed = "NextSpeed";
    internal const string Zigzag = "ToggleZigzag";
    internal const string GuardRail = "ToggleGuardRail";
    internal const string BadRoad = "ToggleBadRoad";
    internal const string Traffic = "ToggleTraffic";
    internal const string Gear = "ToggleGear";
    internal static readonly IReadOnlyDictionary<string, int> Buttons = new Dictionary<string, int>
    {
        [Up] = 4, [Down] = 5, [Gear] = 6, [Reset] = 3, [NextCourse] = 8,
        [NextSpeed] = 9, [Zigzag] = 10, [GuardRail] = 11, [BadRoad] = 12, [Traffic] = 13
    };
}
