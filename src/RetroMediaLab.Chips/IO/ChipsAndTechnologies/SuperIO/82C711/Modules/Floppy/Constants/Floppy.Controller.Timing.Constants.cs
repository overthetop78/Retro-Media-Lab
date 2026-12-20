

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const int RegisterClocks = ReferenceClockHz * RegisterMicroseconds / MicrosecondsPerSecond;
    public const int StandbyHoldClocks = 32;
    public const int StandbyRecoveryClocks = 16;
    public const int SenseSampleClocks = 10;
    public const int StepRateClocksPerUnit = ReferenceClockHz / MillisecondsPerSecond;
    public const int UnitSelectSetupClocks = 96;
    public const int SeekDirectionSetupClocks = 56;
    public const int DirectionStepSetupClocks = 8;
    public const int StepPulseClocks = 56;
    public const int DirectionHoldClocks = 192;
    public const int UnitSelectHoldClocks = 120;
    public const int SeekPreparationClocks = UnitSelectSetupClocks + SeekDirectionSetupClocks + DirectionStepSetupClocks;
    public const int FaultResetClocks = 64;
    public const int ReferenceClockHz = 8000000;
    public const int ReadyPollClocks = 8192;
    public const int ReadyPollUnitClocks = 120;
    public const int HeadUnloadMillisecondsPerUnit = 16;
    public const int HeadLoadMillisecondsPerUnit = 2;
    public const int RevolutionsPerSecond = 5;
    public const int SearchRevolutions = 2;
    public const int RegisterMicroseconds = 12;
    public const int HalfClocksPerClock = 2;
    public const int WriteSignalDelayHalfClocks = 1;
    public const int IndexSkipClocks = 4800;
    public const int CmosIndexSkipClocks = 800;
    public const int UnitResponseClocks = 4;
    public const int CmosUnitResponseClocks = 20;
}
