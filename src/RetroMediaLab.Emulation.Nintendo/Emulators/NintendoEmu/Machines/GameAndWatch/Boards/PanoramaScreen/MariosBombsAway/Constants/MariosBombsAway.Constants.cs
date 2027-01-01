namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.MariosBombsAway.Constants;

internal static class MariosBombsAwayConstants
{
    internal const string Model = ModelConstants.GameWatchMariosBombsAwayPanoramaScreen;
    internal const string Prefix = "nintendoemu.game-watch.marios-bombs-away-panorama-screen.";
    internal const int Width = 800, Height = 412, BytesPerPixel = 4;
    internal const float AspectRatio = 68f / 35f;
    internal const uint LcdBackground = 0xff000000;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchMariosBombsAwayPanoramaScreenControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchMariosBombsAwayPanoramaScreenOptions;
    internal const string Left = "Left", Right = "Right", UpDown = "UpDown";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
