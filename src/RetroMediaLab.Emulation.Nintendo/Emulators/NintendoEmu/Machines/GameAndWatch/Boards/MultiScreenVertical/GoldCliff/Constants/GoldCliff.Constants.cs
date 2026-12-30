namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GoldCliff.Constants;

internal static class GoldCliffConstants
{
    internal const string Model = ModelConstants.GameWatchGoldCliff;
    internal const string Prefix = "nintendoemu.game-watch.gold-cliff.";
    internal const int Width = 960, Height = 1295, BytesPerPixel = 4;
    internal const int LcdNativeWidth = Width, LcdNativeHeight = Height;
    internal const int TopHeight = 628, BottomY = 676, BottomHeight = 619;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 9999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchGoldCliffControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchGoldCliffOptions;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down";
    internal const string Jump = "Jump", Time = "Time", Game = "Game", Continue = "Continue", Alarm = "Alarm", Reset = "Reset";
}
