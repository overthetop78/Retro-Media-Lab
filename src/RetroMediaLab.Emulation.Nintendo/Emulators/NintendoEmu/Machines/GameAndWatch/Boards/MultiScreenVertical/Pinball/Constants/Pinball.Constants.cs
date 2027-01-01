namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball.Constants;

internal static class PinballConstants
{
    internal const string Model = ModelConstants.GameWatchPinball;
    internal const string Prefix = "nintendoemu.game-watch.pinball.";
    internal const int Width = 640, Height = 415, BytesPerPixel = 4;

    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width, OutputHeight = Height * 2 + 20;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumBalls = 3, MaximumScore = 999900;
    internal const int FirstExtraBall = 10000, ExtraBallInterval = 20000;
    internal const int GameOverClockFrames = 4 * 60 * FrameRate;
    internal const int AlarmFrames = 60 * FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string Left = "Left", Right = "Right", Time = "Time";
    internal const string GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchPinballControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchPinballOptions;
}
