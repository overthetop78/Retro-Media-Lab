namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants;

internal static class JudgeConstants
{
    internal const string Model = ModelConstants.GameWatchJudge, Prefix = "nintendoemu.game-watch.judge.";
    internal const string ResourcePrefix = "Emulation.Nintendo.GameAndWatch.Judge.";
    internal const int Width = 640, Height = 400, FrameRate = 60, SampleRate = 44100;
    internal const float AspectRatio = 8f / 5f;
    internal const int SamplesPerFrame = SampleRate / FrameRate, BytesPerPixel = 4;
    internal const int InputGroups = 3, OptionsGroup = 2;
    internal const short SpeakerLevel = 8192;
    internal const string Hit = "Hit", Dodge = "Dodge", GameA = "GameA", GameB = "GameB", Time = "Time", Reset = "Reset";
    internal const string ControlsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeControls, OptionsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeOptions;
    internal const string SecondControlsVisual = PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls;
}
