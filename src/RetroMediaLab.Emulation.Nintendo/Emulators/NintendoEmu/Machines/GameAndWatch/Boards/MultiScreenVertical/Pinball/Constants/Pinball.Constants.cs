namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball.Constants;

internal static class PinballConstants
{
    internal const string Model = ModelConstants.GameWatchPinball;
    internal const string Prefix = "nintendoemu.game-watch.pinball.";
    internal const int Width = 1024, Height = 1411, BytesPerPixel = 4;
    internal const int LcdNativeWidth = 1024, LcdNativeHeight = 1411;
    internal const int TopHeight = 677, BottomY = 725, BottomHeight = 686;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumBalls = 3, MaximumScore = 999900;
    internal const int FirstExtraBall = 10000, ExtraBallInterval = 20000;
    internal const int GameOverClockFrames = 4 * 60 * FrameRate;
    internal const int AlarmFrames = 60 * FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", Time = "Time";
    internal const string GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchPinballControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchPinballOptions;
}
