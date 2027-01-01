namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.CrabGrab.Constants;

internal static class CrabGrabConstants
{
    internal const string Model = ModelConstants.GameWatchCrabGrab;
    internal const string Prefix = "nintendoemu.game-watch.crab-grab.";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchCrabGrabControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchCrabGrabOptions;
    internal const string Left = "Left", Right = "Right", Up = "Up", Down = "Down", Time = "Time", GameA = "GameA", GameB = "GameB", Reset = "Reset", Alarm = "Alarm";
    internal const int OscillatorHz = 32768, LcdThreshold = 17, LcdMaximumCharge = 34;
    internal const int FrameRate = 60, SampleRate = 44100, SamplesPerFrame = SampleRate / FrameRate;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const uint LcdBackground = 0xff848988;
    internal const int Width = 400, Height = 700, BytesPerPixel = 4;
    internal const float AspectRatio = 4f / 7f;
}
