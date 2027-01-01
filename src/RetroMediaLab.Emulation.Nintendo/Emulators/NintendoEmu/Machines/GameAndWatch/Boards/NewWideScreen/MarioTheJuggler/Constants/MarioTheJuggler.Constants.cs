namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler.Constants;

internal static class MarioTheJugglerConstants
{
    internal const string Model = ModelConstants.GameWatchMarioTheJugglerNewWideScreen;
    internal const string Prefix = "nintendoemu.game-watch.mario-the-juggler-new-wide-screen.";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchMarioTheJugglerControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchMarioTheJugglerOptions;
    internal const string Left = "Left", Right = "Right", Time = "Time", GameA = "GameA", GameB = "GameB", Reset = "Reset", Alarm = "Alarm";
    internal const int OscillatorHz = 32768, LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int Width = 800, Height = 533, BytesPerPixel = 4;
    internal const float AspectRatio = 3f / 2f;
    internal const uint LcdBackground = 0xff7b8f86;
}
