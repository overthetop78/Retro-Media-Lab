namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants;

internal static class LionConstants
{
    internal const string Model = ModelConstants.GameWatchLion, Prefix = "nintendoemu.game-watch.lion.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Lion.";
    internal const int Width = 640, Height = 400, FrameRate = 60, SampleRate = 44100;
    internal const float AspectRatio = 8f / 5f;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    // Centrage du décor et de tous les LCD dans la surface de sortie, en pixels.
    internal const int OutputOffsetX = -2, OutputOffsetY = -7;
    internal const uint LcdBackground = 0xff81928c;
    internal const int FramePhaseUnit = 1000;
    internal const int EscapeStepPhase = FrameRate * 360;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchLionControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchLionOptions;
}
