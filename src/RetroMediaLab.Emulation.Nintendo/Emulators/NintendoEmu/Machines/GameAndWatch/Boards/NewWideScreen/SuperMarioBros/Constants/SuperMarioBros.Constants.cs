namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.SuperMarioBros.Constants;

internal static class SuperMarioBrosConstants
{
    internal const string Model = ModelConstants.GameWatchSuperMarioBrosNewWideScreen;
    internal const string Prefix = "nintendoemu.game-watch.super-mario-bros-new-wide-screen.";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchSuperMarioBrosControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchSuperMarioBrosOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Jump = "Jump";
    internal const string Time = "Time", Game = "Game", Reset = "Reset", Alarm = "Alarm";
    internal const int OscillatorHz = 32768;
    internal const int LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int Width = 800, Height = 533, BytesPerPixel = 4;
    internal const float AspectRatio = 3f / 2f;
    internal const uint LcdBackground = 0xff839189;
}
