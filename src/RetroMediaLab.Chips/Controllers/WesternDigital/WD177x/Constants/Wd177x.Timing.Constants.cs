namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;

public static partial class Wd177xConstants
{
    public const int SpinUpIndexes = 6;
    public const int MotorOffIndexes = 9;
    public const int SearchIndexes = 5;
    public const int VerifyIndexes = 6;
    public const int MaximumRestoreSteps = 255;
    public const int MfmDirectionClocks = 192;
    public const int FmDirectionClocks = 384;
    public const int MfmStepPulseClocks = 32;
    public const int FmStepPulseClocks = 64;
    public const int VerifySettleMilliseconds = 30;
    public const int SiliconClock = 8_000_000;
    public const int HalfClocksPerClock = 2;
    public const int MfmCellClocks = 16;
    public const int FmCellClocks = 32;
    public const int HalfCellDivisor = 2;
    public const int QuarterCellDivisor = 4;
    public const int MillisecondsPerSecond = 1_000;
    public const int Wd1770SettleMilliseconds = 30;
    public const int Wd1772SettleMilliseconds = 15;
    public const int CpuClock = 2_000_000;
    public const int DoubleDensityBytesPerSecond = 31_250;
    public const int SingleDensityBytesPerSecond = 15_625;
    public static IReadOnlyList<int> StepMilliseconds { get; } = Array.AsReadOnly<int>([6, 12, 20, 30]);
    public static IReadOnlyList<int> Wd1772StepMilliseconds { get; } = Array.AsReadOnly<int>([6, 12, 2, 3]);
}
