namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing.Constants;

internal static class BoxingConstants
{
    internal const string Model = ModelConstants.GameWatchBoxing;
    internal const string Prefix = "nintendoemu.game-watch.boxing.";
    internal const int Width = 800, Height = 247, BytesPerPixel = 4;
    internal const float AspectRatio = 94f / 29f;
    internal const uint LcdBackground = 0xff80928a;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 3, OptionsGroup = 2;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchBoxingControls;
    internal const string Player2Visual = PeripheralHardwareIds.NintendoGameWatchBoxingPlayer2;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchBoxingOptions;
    internal const string Up = "Up", Down = "Down";
    internal const string Left = "Left", Right = "Right", Hit = "Hit";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
