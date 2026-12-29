namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants;

internal static class BlockKuzushiInputConstants
{
    internal const string Up = "Up", Down = "Down", AnalogAxis = "paddle-axis";
    internal const string Serve = "Serve", Reset = "Start", NextGame = "NextGame", NextBalls = "NextBalls";
    internal static readonly IReadOnlyDictionary<string, int> Buttons = new Dictionary<string, int>
    { [Up] = 4, [Down] = 5, [Serve] = 6, [Reset] = 3, [NextGame] = 8, [NextBalls] = 9 };
}
