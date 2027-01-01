namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.BalloonFight.Constants;

internal static class BalloonFightConstants
{
    internal const string Model = ModelConstants.GameWatchBalloonFightCrystalScreen;
    internal const string Prefix = "nintendoemu.game-watch.balloon-fight-crystal-screen.";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchBalloonFightCrystalControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchBalloonFightCrystalOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Eject = "Eject";
    internal const string Time = "Time", Game = "Game", Reset = "Reset", Alarm = "Alarm";
    internal const int OscillatorHz = 32768;
    internal const int LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int Width = 800, Height = 492, BytesPerPixel = 4;
    internal const float AspectRatio = 13f / 8f;
    internal const uint LcdBackground = 0xff798873;
}
