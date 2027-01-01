namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Constants;

internal static class SafebusterConstants
{
    internal const string Model = ModelConstants.GameWatchSafebuster;
    internal const string Prefix = "nintendoemu.game-watch.safebuster.";
    internal const int Width = 640, Height = 415, BytesPerPixel = 4;
    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width, OutputHeight = Height * 2 + 20;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;

    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string Left = "Left", Right = "Right", Time = "Time";
    internal const string GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchSafebusterControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchSafebusterOptions;
}
