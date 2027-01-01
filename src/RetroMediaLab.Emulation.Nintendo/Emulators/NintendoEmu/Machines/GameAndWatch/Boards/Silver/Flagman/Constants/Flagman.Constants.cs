namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
internal static class FlagmanConstants
{
    internal const string Model = ModelConstants.GameWatchFlagman, Prefix = "nintendoemu.game-watch.flagman.";
    internal const int Width = 640, Height = 400, FrameRate = 60, SampleRate = 44100;
    internal const float AspectRatio = 8f / 5f;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 2, OptionsGroup = 1, InitialLives = 3, MaximumScore = 100, StoredFlags = 60;
    internal const int RoundPauseFrames = 54, CueFrames = 40, CueLeadFrames = 14, CueEndFrames = 28;
    internal const int GameAResponseSamples = SampleRate * 52 / 10, SettingRepeatFrames = 15;
    internal const short SpeakerLevel = 8192;
    internal const uint LcdBackground = 0xff747653;
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchFlagmanControls;
    internal const string OptionsVisual = PeripheralHardwareIds.NintendoGameWatchFlagmanOptions;
    internal const string Number1 = "Number1", Number2 = "Number2", Number3 = "Number3", Number4 = "Number4";
    internal const string Time = "Time", GameA = "GameA", GameB = "GameB", Reset = "Reset";
    internal const int StateVersion = 1;
}
