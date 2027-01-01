namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants;

internal static class BombSweeperConstants
{
    internal const string Model = ModelConstants.GameWatchBombSweeper;
    internal const string Prefix = "nintendoemu.game-watch.bomb-sweeper.";
    internal const int Width = 640, Height = 415, BytesPerPixel = 4;
    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width, OutputHeight = Height * 2 + 20;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;

    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 9999;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchBombSweeperControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchBombSweeperOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
