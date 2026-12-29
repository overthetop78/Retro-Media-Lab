namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

internal static class ComputerTvGameInputConstants
{
    internal const string Down = "Down", Right = "Right", Pass = "Pass", Place = "Place";
    internal const string ModeA = "ModeA", ModeB = "ModeB", ModeC = "ModeC", ModeD = "ModeD";
    internal const string Reset = "Reset", Judge = "Judge";
    internal const string LeftVisual = PeripheralHardwareIds.NintendoComputerTvGameLeft, RightVisual = PeripheralHardwareIds.NintendoComputerTvGameRight, OptionsVisual = PeripheralHardwareIds.NintendoComputerTvGameOptions;
    internal static readonly IReadOnlyDictionary<string, int> PlayerButtons = new Dictionary<string, int>
        { [Down] = 0, [Right] = 1, [Pass] = 2, [Place] = 4 };
    internal static readonly IReadOnlyDictionary<string, int> PanelButtons = new Dictionary<string, int>
        { [ModeD] = 0, [ModeC] = 1, [ModeB] = 2, [ModeA] = 3, [Reset] = 5, [Judge] = 6 };
}
