namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Constants;

internal static class SnoopyTennisConstants
{
    internal const string Model = ModelConstants.GameWatchSnoopyTennis, Prefix = "nintendoemu.game-watch.snoopy-tennis.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.SnoopyTennis.";
    internal const int Width = 1628, Height = 1080, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1;
    internal const int LcdNativeWidth = 1544, LcdNativeHeight = 1024;
    internal const uint LcdBackground = 0xff94a9a4;
    internal const int FramePhaseUnit = 1000;
    internal const short SpeakerLevel = 8192;
    internal const string Left = "Left", Right = "Right", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset", Alarm = "Alarm";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchSnoopyTennisControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchSnoopyTennisOptions;
}
