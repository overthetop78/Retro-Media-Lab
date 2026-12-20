

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const int LowCurrentCylinder = 42;
    public const int DriveCount = 4;
    public const int AllDrivesMask = (1 << DriveCount) - 1;
    public const byte UnitMask = 0x03;
    public const byte HeadMask = 0x04;
    public const byte UnitHeadMask = UnitMask | HeadMask;
    public const byte TwoSidedPin = 0x08;
    public const byte TrackZeroPin = 0x10;
    public const byte ReadyPin = 0x20;
    public const byte WriteProtectedPin = 0x40;
    public const byte FaultPin = 0x80;
    public const byte StatusPinsMask = TwoSidedPin | TrackZeroPin | ReadyPin | WriteProtectedPin | FaultPin;
    public const int RecalibrationSteps = 77;
    public const int CmosRecalibrationSteps = 255;
    public const int StepRateShift = 4;
    public const int StepRateUnits = 16;
    public const int HeadUnloadMask = 0x0f;
    public const int HeadUnloadUnits = 16;
    public const int HeadLoadShift = 1;
    public const int HeadLoadUnits = 128;
    public const int TowardCylinderZero = -1;
    public const int AwayFromCylinderZero = 1;
    public const int DriveCommandBytes = 2;
}
