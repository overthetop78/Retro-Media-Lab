namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants;

internal static class Racing112ConfigurationConstants
{
    internal const string Model = "ColorTvGameRacing112";
    internal const string Prefix = "nintendoemu.racing112.";
    internal const string Course = Prefix + "course";
    internal const string Speed = Prefix + "speed";
    internal const string Zigzag = Prefix + "zigzag";
    internal const string GuardRail = Prefix + "guard-rail";
    internal const string BadRoad = Prefix + "bad-road";
    internal const string Traffic = Prefix + "dense-traffic";
    internal const string Wide = "wide";
    internal const string Narrow = "narrow";
    internal const string TwoPlayers = "two-players";
    internal const string Low = "low";
    internal const string Medium = "medium";
    internal const string High = "high";
    internal const string ResourcePrefix = "Emulation.Nintendo.Racing112.";
    internal const string VisualId = PeripheralHardwareIds.NintendoRacing112Wheel;
    internal const string RightVisualId = PeripheralHardwareIds.NintendoRacing112Paddle;
    internal const string OptionsVisualId = PeripheralHardwareIds.NintendoRacing112Options;
    internal const string ResourceController = ResourcePrefix + "Controller";
    internal const string HardwareResource = "Emulation.Nintendo.Hardware.MitsubishiM58820P";
    internal const int InputGroupCount = 3;
    internal const int OptionsGroup = 2;
}
