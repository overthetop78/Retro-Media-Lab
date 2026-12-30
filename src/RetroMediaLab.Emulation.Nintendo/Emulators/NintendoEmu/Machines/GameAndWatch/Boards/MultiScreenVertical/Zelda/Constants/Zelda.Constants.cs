namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda.Constants;

internal static class ZeldaConstants
{
    internal const string Model = ModelConstants.GameWatchZelda;
    internal const string Prefix = "nintendoemu.game-watch.zelda.";
    internal const int Width = 960, Height = 1366, BytesPerPixel = 4;
    internal const int LcdNativeWidth = Width, LcdNativeHeight = Height;
    internal const int TopHeight = 673, BottomY = 721, BottomHeight = 645;
    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 9999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchZeldaControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchZeldaOptions;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down";
    internal const string Attack = "Attack", Time = "Time", Game = "Game", Continue = "Continue", Alarm = "Alarm", Reset = "Reset";
}
