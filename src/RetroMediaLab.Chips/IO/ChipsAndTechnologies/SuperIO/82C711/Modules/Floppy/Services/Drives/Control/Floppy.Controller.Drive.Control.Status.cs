using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 drive-control section: physical STEP requests, PCN and interrupt causes.</summary>
/// <remarks>The board supplies ST3 input pins and applies STEP to its drives. In particular,
/// resetting the controller does not magically move a physical drive to cylinder zero.</remarks>
internal sealed partial class FloppyControllerDriveControl
    : IFloppyControllerDriveControl
{

    public void SenseDriveStatus(byte unitHead)
    {
        _sensePending = true;
        _senseUnitHead = (byte)(unitHead & FloppyConstants.UnitHeadMask);
        if (ReadyScanBusy)
        {
            _pollPending = true;
            _signalPhase = FloppyControllerDrivePhase.Idle;
            _signalDelay = 0;
        }
        if (!SignalsBusy) StartDueDrive();
    }

    private bool Ready(int unit) => (_statusPins(unit) & FloppyConstants.ReadyPin) != 0;
    private bool TrackZero(int unit) => (_statusPins(unit) & FloppyConstants.TrackZeroPin) != 0;

    private static int CheckedUnit(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, FloppyConstants.DriveCount);
        return unit;
    }
}
