namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic.Constants;

internal static class OilPanicConstants
{
    internal const string Model = ModelConstants.GameWatchOilPanic;
    internal const string Prefix = "nintendoemu.game-watch.oil-panic.";
    internal const int Width = 1084, Height = 1440, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 1024, LcdNativeHeight = 1360;
    internal const uint LcdBackground = 0xff262727;
    internal const int FramePhaseUnit = 1000;
    internal const int PourFrames = 66, AwardStepPhase = 4800, MissStepPhase = 30000;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchOilPanicControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchOilPanicOptions;
}
