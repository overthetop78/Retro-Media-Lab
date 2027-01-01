namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros.Constants;

internal static class MarioBrosConstants
{
    internal const string Model = ModelConstants.GameWatchMarioBros;
    internal const string Prefix = "nintendoemu.game-watch.mario-bros.";
    internal const int Width = 640, Height = 415, BytesPerPixel = 4;
    internal const float AspectRatio = 54f / 35f;
    internal const int OutputWidth = Width * 2 + 26, OutputHeight = Height;
    internal const float OutputAspectRatio = (float)OutputWidth / OutputHeight;

    internal const uint LcdBackground = 0xff262727;
    internal const int OscillatorHz = 32768, DividerTickHz = OscillatorHz / 2048;
    internal const int LcdSampleTicks = 32, LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int MaximumScore = 999, InputGroups = 2, OptionsGroup = 1;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchMarioBrosControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchMarioBrosOptions;
    internal const short SpeakerLevel = 8192;
    internal const string LeftUp = "LeftUp", LeftDown = "LeftDown", RightUp = "RightUp", RightDown = "RightDown";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Alarm = "Alarm", Reset = "Reset";
}
