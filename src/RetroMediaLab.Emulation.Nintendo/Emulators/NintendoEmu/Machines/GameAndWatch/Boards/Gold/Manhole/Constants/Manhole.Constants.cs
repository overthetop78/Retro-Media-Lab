namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Constants;

internal static class ManholeConstants
{
    internal const string Model = ModelConstants.GameWatchManhole, Prefix = "nintendoemu.game-watch.manhole.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Manhole.";
    internal const int Width = 640, Height = 400, FrameRate = 60, SampleRate = 44100;
    internal const float AspectRatio = 8f / 5f;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const uint LcdBackground = 0xff81908a;
    internal const int FramePhaseUnit = 1000;
    internal const int GameStepPhase = FrameRate * 500, GameBSpeedPhasePerPoint = FrameRate * 5;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchManholeControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchManholeOptions;
}
