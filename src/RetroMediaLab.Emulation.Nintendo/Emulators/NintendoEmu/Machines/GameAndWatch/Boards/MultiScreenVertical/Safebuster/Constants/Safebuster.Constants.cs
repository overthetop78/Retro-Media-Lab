namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Constants;

internal static class SafebusterConstants
{
    internal const string Model = ModelConstants.GameWatchSafebuster;
    internal const string Prefix = "nintendoemu.game-watch.safebuster.";
    internal const int Width = 960, Height = 1305, BytesPerPixel = 4;
    internal const int LcdNativeWidth = Width, LcdNativeHeight = Height;
    internal const int TopHeight = 623, BottomY = 671, BottomHeight = 634;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", Time = "Time";
    internal const string GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchSafebusterControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchSafebusterOptions;
}
