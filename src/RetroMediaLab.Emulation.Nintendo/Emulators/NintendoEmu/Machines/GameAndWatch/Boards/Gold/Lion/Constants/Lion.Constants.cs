namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants;

internal static class LionConstants
{
    internal const string Model = ModelConstants.GameWatchLion, Prefix = "nintendoemu.game-watch.lion.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Lion.";
    internal const int Width = 1646, Height = 1080, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 2048, LcdNativeHeight = 1348;
    // Centrage du décor et de tous les LCD dans la surface de sortie, en pixels.
    internal const int OutputOffsetX = -6, OutputOffsetY = -19;
    internal const uint LcdBackground = 0xff81928c;
    internal const int FramePhaseUnit = 1000;
    internal const int EscapeStepPhase = FrameRate * 360;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchLionControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchLionOptions;
}
