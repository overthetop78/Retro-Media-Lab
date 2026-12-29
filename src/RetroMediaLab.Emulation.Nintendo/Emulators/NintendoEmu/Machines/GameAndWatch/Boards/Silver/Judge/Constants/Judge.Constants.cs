namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants;

internal static class JudgeConstants
{
    internal const string Model = ModelConstants.GameWatchJudge, Prefix = "nintendoemu.game-watch.judge.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Judge.";
    internal const int Width = 1647, Height = 1080, FrameRate = 60, SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 3, OptionsGroup = 2;
    internal const short SpeakerLevel = 8192;
    internal const string Hit = "Hit", Dodge = "Dodge", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeOptions;
    internal const string SecondControlsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls;
}
