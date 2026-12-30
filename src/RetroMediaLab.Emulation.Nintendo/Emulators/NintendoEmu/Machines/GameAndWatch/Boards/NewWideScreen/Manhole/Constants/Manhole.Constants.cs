namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.Manhole.Constants;

internal static class ManholeConstants
{
    internal const string Model = ModelConstants.GameWatchManholeNewWideScreen;
    internal const string Prefix = "nintendoemu.game-watch.manhole-new-wide-screen.";
    internal const int Width = 1560, Height = 1080, BytesPerPixel = 4;
    internal const int LcdNativeWidth = Width, LcdNativeHeight = Height;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768;
    internal const int LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenOptions;
    internal const short SpeakerLevel = 8192;
    internal const string LeftUp = "LeftUp", RightUp = "RightUp", LeftDown = "LeftDown", RightDown = "RightDown";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
