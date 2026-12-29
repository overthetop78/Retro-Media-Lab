namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants;

internal static class ColorTvGame15InputConstants
{
    internal const string Up = "Up";
    internal const string Down = "Down";
    internal const string AnalogAxis = "paddle-axis";
    internal const string Reset = "Reset";
    internal const string NextGame = "NextGame";
    internal const string Doubles = "ToggleDoubles";
    internal const string SmallLeft = "ToggleSmallLeft";
    internal const string SmallRight = "ToggleSmallRight";
    internal const string FastBall = "ToggleFastBall";
    internal const string Fire = "Fire";
    internal static readonly IReadOnlyDictionary<string, int> Buttons = new Dictionary<string, int>
    {
        [Up] = 4, [Down] = 5, [Reset] = 3, [NextGame] = 8, [Doubles] = 9,
        [SmallLeft] = 10, [SmallRight] = 11, [FastBall] = 12, [Fire] = 13
    };
}
