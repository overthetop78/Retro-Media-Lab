namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants;

internal static class ColorTvGame6ConfigurationConstants
{
    internal const string Model = "ColorTvGame6";
    internal const string DisplayName = "Color TV-Game 6";
    internal const string BackendModel = "ctg6";
    internal const string Prefix = "nintendoemu.colortvgame6.";
    internal const string Revision = Prefix + "revision";
    internal const string Game = Prefix + "game";
    internal const string Doubles = Prefix + "doubles";
    internal const string SmallLeftPaddle = Prefix + "small-left-paddle";
    internal const string SmallRightPaddle = Prefix + "small-right-paddle";
    internal const string FastBall = Prefix + "fast-ball";
    internal const string Ctg6S = "ctg6s";
    internal const string Ctg6V = "ctg6v";
    internal const string Volleyball = "volleyball";
    internal const string Tennis = "tennis";
    internal const string Hockey = "hockey";
    internal const string ResourcePrefix = "Emulation.Nintendo.ColorTvGame6.";
    internal const string ResourceRevision = "Controllers.Revision";
    internal const string ResourceGame = "Emulation.Nintendo.Common.Game";
    internal const string ResourceDoubles = "Emulation.Nintendo.Common.Doubles";
    internal const string ResourceSmallLeft = "Emulation.Nintendo.Common.SmallLeftPaddle";
    internal const string ResourceSmallRight = "Emulation.Nintendo.Common.SmallRightPaddle";
    internal const string ResourceFastBall = "Emulation.Nintendo.Common.FastBall";
    internal const string ResourceController = ResourcePrefix + "Controller";
    internal const string ResourceReset = "Common.Reset";
    internal const string ResourceLogic = "Emulation.Nintendo.Common.Logic";
    internal const string VisualId = PeripheralHardwareIds.NintendoColorTvGame6Controls;
    internal const string RightVisualId = PeripheralHardwareIds.NintendoColorTvGame6RightControls;
    internal const string OptionsVisualId = PeripheralHardwareIds.NintendoColorTvGame6Options;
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
