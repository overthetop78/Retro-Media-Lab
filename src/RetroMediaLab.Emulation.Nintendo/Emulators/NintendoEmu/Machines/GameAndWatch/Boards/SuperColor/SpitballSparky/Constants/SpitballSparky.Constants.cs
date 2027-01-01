namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.SpitballSparky.Constants;

internal static class SpitballSparkyConstants
{
    internal const string Model = ModelConstants.GameWatchSpitballSparky;
    internal const string Prefix = "nintendoemu.game-watch.spitball-sparky.";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchSpitballSparkyControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchSpitballSparkyOptions;
    internal const string Left = "Left", Right = "Right", Shooter = "Shooter", Time = "Time", GameA = "GameA", GameB = "GameB", Reset = "Reset", Alarm = "Alarm";
    internal const int OscillatorHz = 32768, LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const uint LcdBackground = 0xff848988;
    internal const int Width = 400, Height = 700, BytesPerPixel = 4;
    internal const float AspectRatio = 4f / 7f;
}
