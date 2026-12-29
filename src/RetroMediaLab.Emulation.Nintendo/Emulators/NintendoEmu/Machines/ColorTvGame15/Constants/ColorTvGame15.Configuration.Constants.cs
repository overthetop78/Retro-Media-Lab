namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants;

internal static class ColorTvGame15ConfigurationConstants
{
    internal const string Model = "ColorTvGame15";
    internal const string Prefix = "nintendoemu.colortvgame15.";
    internal const string Revision = Prefix + "revision";
    internal const string Game = Prefix + "game";
    internal const string Doubles = Prefix + "doubles";
    internal const string SmallLeftPaddle = Prefix + "small-left-paddle";
    internal const string SmallRightPaddle = Prefix + "small-right-paddle";
    internal const string FastBall = Prefix + "fast-ball";
    internal const string Ctg15S = "ctg15s";
    internal const string Ctg15V = "ctg15v";
    internal const string TennisA = "tennis-a";
    internal const string TennisB = "tennis-b";
    internal const string HockeyA = "hockey-a";
    internal const string HockeyB = "hockey-b";
    internal const string VolleyballA = "volleyball-a";
    internal const string VolleyballB = "volleyball-b";
    internal const string PingPong = "ping-pong";
    internal const string Shooting = "shooting";
    internal const string ResourcePrefix = "Emulation.Nintendo.ColorTvGame15.";
    internal const string ResourceRevision = "Controllers.Revision";
    internal const string ResourceGame = "Emulation.Nintendo.Common.Game";
    internal const string ResourceDoubles = "Emulation.Nintendo.Common.Doubles";
    internal const string ResourceSmallLeft = "Emulation.Nintendo.Common.SmallLeftPaddle";
    internal const string ResourceSmallRight = "Emulation.Nintendo.Common.SmallRightPaddle";
    internal const string ResourceFastBall = "Emulation.Nintendo.Common.FastBall";
    internal const string ResourceController = ResourcePrefix + "Controller";
    internal const string ResourceReset = "Common.Reset";
    internal const string ResourceLogic = "Emulation.Nintendo.Common.Logic";
    internal const string VisualId = PeripheralHardwareIds.NintendoColorTvGame15Controls;
    internal const string RightVisualId = PeripheralHardwareIds.NintendoColorTvGame15RightControls;
    internal const string OptionsVisualId = PeripheralHardwareIds.NintendoColorTvGame15Options;
    internal const int ControllerCount = 2;
    // Deux molettes et un panneau de commandes ; ce troisième groupe n'est pas un port physique.
    internal const int InputGroupCount = 3;
    internal const int OptionsGroup = 2;
    internal const int UpButtonIndex = 4;
    internal const int DownButtonIndex = 5;
    internal const int ResetButtonIndex = 3;
    internal const int KeyboardPaddleStep = ushort.MaxValue * 11 / 810;
    internal const int PointerPaddleStep = ushort.MaxValue / 810;
    internal const int InitialPaddlePosition = ushort.MaxValue / 2;
    internal const int VideoBytesPerPixel = 4;
    internal const float VideoAspectRatio = 4f / 3f;
    internal const int NominalFrameRate = 60;
    internal const int AudioSampleRate = 44100;
}
