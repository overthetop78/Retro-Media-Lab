namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Constants;

internal static class TurtleBridgeConstants
{
    internal const string Model = ModelConstants.GameWatchTurtleBridge, Prefix = "nintendoemu.game-watch.turtle-bridge.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.TurtleBridge.";
    internal const int Width = 1628, Height = 1080, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 1544, LcdNativeHeight = 1024;
    internal const uint LcdBackground = 0xffa1b7af;
    internal const int FramePhaseUnit = 1000;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchTurtleBridgeControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchTurtleBridgeOptions;
}
