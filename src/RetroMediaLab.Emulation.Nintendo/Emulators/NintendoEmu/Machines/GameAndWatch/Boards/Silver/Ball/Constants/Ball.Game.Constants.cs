namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
/// <summary>Cadences et sons issus des routines Ball AC-01, sans exécution du programme.</summary>
internal static class BallGameConstants
{
    internal const int ReferenceCyclesPerSecond = 16384;
    internal const int PassCycles = 185, StepCycles = 908;
    internal const int CatchPasses = 2, MinimumPeriod = 3;
    internal const int MaximumScore = 10000, SettingRepeatFrames = 15;
    internal const int IdleMinutes = 6;
    internal const int InnerFrequency = 1638, MiddleFrequency = 2048, OuterFrequency = 2521;
    internal const int StepToneMilliseconds = 10, CatchFrequency = 1024, CatchMilliseconds = 16;
    internal const int CrushFrequency = 817, CrushMilliseconds = 313;
    internal const int StateVersion = 2;
}
