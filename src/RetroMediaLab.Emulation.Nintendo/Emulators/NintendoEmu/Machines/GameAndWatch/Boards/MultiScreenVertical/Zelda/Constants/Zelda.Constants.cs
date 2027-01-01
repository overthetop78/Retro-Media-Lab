namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda.Constants;

internal static class ZeldaConstants
{
    internal const string Model = ModelConstants.GameWatchZelda;
    internal const string Prefix = "nintendoemu.game-watch.zelda.";
    internal const int Width = 640, Height = 415, BytesPerPixel = 4;
    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width, OutputHeight = Height * 2 + 20;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;

    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 9999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchZeldaControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchZeldaOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down";
    internal const string Attack = "Attack", Time = "Time", Game = "Game", Continue = "Continue", Alarm = "Alarm", Reset = "Reset";
}
