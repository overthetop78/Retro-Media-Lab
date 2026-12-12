namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;

internal static class ActivatorCommandIds
{
    internal const string Zone1Lower = "Activator.Zone1.Lower", Zone1Upper = "Activator.Zone1.Upper";
    internal const string Zone2Lower = "Activator.Zone2.Lower", Zone2Upper = "Activator.Zone2.Upper";
    internal const string Zone3Lower = "Activator.Zone3.Lower", Zone3Upper = "Activator.Zone3.Upper";
    internal const string Zone4Lower = "Activator.Zone4.Lower", Zone4Upper = "Activator.Zone4.Upper";
    internal const string Zone5Lower = "Activator.Zone5.Lower", Zone5Upper = "Activator.Zone5.Upper";
    internal const string Zone6Lower = "Activator.Zone6.Lower", Zone6Upper = "Activator.Zone6.Upper";
    internal const string Zone7Lower = "Activator.Zone7.Lower", Zone7Upper = "Activator.Zone7.Upper";
    internal const string Zone8Lower = "Activator.Zone8.Lower", Zone8Upper = "Activator.Zone8.Upper";
    internal static readonly string[] Zones = [Zone1Lower, Zone1Upper, Zone2Lower, Zone2Upper, Zone3Lower,
        Zone3Upper, Zone4Lower, Zone4Upper, Zone5Lower, Zone5Upper, Zone6Lower, Zone6Upper, Zone7Lower, Zone7Upper, Zone8Lower, Zone8Upper];
}

internal static class SegaInputCommandIds
{
    internal const string SaturnMultitapName = "6 Player Adaptor";
    internal const string FishingZ = "Fishing.Z", FishingZNegative = FishingZ + ".Negative", FishingZPositive = FishingZ + ".Positive";
    internal const string PauseName = "PAUSE", ResetName = "RESET";
    internal const string Mouse = "MegaMouse.", LightPhaser = "LightPhaser.", Menacer = "Menacer.", Justifier = "Justifier.";
    internal const string Paddle = "Paddle.", SportsPad = "SportsPad.", GraphicBoard = "GraphicBoard.", Smash = "Smash.";
    internal const string Pico = "Pico.", Terebi = "TerebiOekaki.", Xe1Ap = "Xe1Ap.";
    internal const string XNegative = "X.Negative", XPositive = "X.Positive", YNegative = "Y.Negative", YPositive = "Y.Positive";
    internal const string ZNegative = "Z.Negative", ZPositive = "Z.Positive";
    internal const string WheelNegative = "Wheel.Negative", WheelPositive = "Wheel.Positive";
    internal const string AxisX = "X", AxisY = "Y", AxisZ = "Z";
    internal const string Trigger = "Trigger", Left = "Left", Right = "Right", Middle = "Middle", Start = "Start";
    internal const string Button1 = "Button1", Button2 = "Button2", Auxiliary = "Auxiliary", Pen = "Pen", Do = "DO", Menu = "Menu";
    internal const string Red = "Red", PreviousPage = "PreviousPage", NextPage = "NextPage", Storyware = "Storyware";
    internal const string Up = "Up", Down = "Down", DirectionLeft = "Direction.Left", DirectionRight = "Direction.Right";
    internal const string Zone = "Zone", ButtonA = "A", ButtonB = "B", ButtonC = "C", ButtonD = "D", ButtonZ = "Z", ButtonE1 = "E1", ButtonE2 = "E2", Select = "Select";
    internal const string ResourcePrefix = "Emulation.Sega.Input.";
    internal const string ResourceMouseMiddle = "Emulation.Mouse.Button.Middle";
    internal const string XMinusLabel = "X−", XPlusLabel = "X+", YMinusLabel = "Y−", YPlusLabel = "Y+", ZMinusLabel = "Z−", ZPlusLabel = "Z+";
    internal const string StartLabel = "START", SelectLabel = "SELECT", PenLabel = "PEN", MenuLabel = "MENU";
    internal const string TeamPlayerName = "Team Player", MasterTapName = "Master Tap", WayPlayName = "4 Way Play";
    internal const string JustifierName = "Justifier", GraphicBoardName = "Graphic Board", SmashName = "Smash Controller", PicoName = "Pico", TerebiName = "Terebi Oekaki";
    internal const int SensorCount = 16, SmashZoneCount = 9, DigitalThresholdDivisor = 2;
}
