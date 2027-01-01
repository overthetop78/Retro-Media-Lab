namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.TableTop.MariosCementFactory.Constants;

internal static class MariosCementFactoryConstants
{
    internal const string Model = ModelConstants.GameWatchMariosCementFactoryTableTop;
    internal const string Prefix = "nintendoemu.game-watch.marios-cement-factory-table-top.";
    internal const int Width = 800, Height = 602, BytesPerPixel = 4;
    internal const float AspectRatio = 93f / 70f;
    internal const uint LcdBackground = 0xff000000;
    internal const int OscillatorHz = 32768;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryTableTopControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryTableTopOptions;
    internal const string Left = "Left", Right = "Right", Open = "Open";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
