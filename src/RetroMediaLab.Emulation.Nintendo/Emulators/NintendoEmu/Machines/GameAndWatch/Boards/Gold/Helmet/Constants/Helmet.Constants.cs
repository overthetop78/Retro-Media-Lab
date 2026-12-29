namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Constants;

internal static class HelmetConstants
{
    internal const string Model = ModelConstants.GameWatchHelmet, Prefix = "nintendoemu.game-watch.helmet.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Helmet.";
    internal const int Width = 1657, Height = 1080, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 2048, LcdNativeHeight = 1348;
    internal const uint LcdBackground = 0xff819288;
    internal const int FramePhaseUnit = 1000;
    internal const int GameStepPhase = FrameRate * 160, GameBSpeedPhasePerPoint = 24;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchHelmetControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchHelmetOptions;
}
