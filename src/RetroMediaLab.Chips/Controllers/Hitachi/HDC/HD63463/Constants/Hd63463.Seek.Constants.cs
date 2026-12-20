namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const byte ParallelSeek = 0x01;

    public const int StepHighShift = 3;

    public const int StepHighMultiplier = 3;

    public const int StepHighOffset = 1;

    public const int DefaultStepHighCycles = 3;

    public const int FastestStepHighCycles = 2;

    public const int FastestStepLowCycles = 5;

    public const int DefaultNormalStepLowCycles = 988;

    public const int NormalStepLowMultiplier = 1280;

    public const int NormalStepLowOffset = 2364;

    public const int DefaultParallelStepLowCycles = 27;

    public const int ParallelStepLowMultiplier = 6;

    public const int ParallelStepLowOffset = 28;

    public const int DirectionSetupCycles = 270;

    public const int RecalibrateExtraPulses = 9;

    public const int StepLowParameter = 2;

    public const int SeekParameterLength = 4;

    public const int SeekResultLength = 4;

    public const int SeekResultUnits = 3;
}
