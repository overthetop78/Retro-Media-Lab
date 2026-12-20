using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 drive-control section: physical STEP requests, PCN and interrupt causes.</summary>
/// <remarks>The board supplies ST3 input pins and applies STEP to its drives. In particular,
/// resetting the controller does not magically move a physical drive to cylinder zero.</remarks>
public sealed partial class Upd765DriveControl
    : IUpd765DriveControl
{

    public void SenseDriveStatus(byte unitHead)
    {
        _sensePending = true;
        _senseUnitHead = (byte)(unitHead & Upd765Constants.UnitHeadMask);
        if (ReadyScanBusy)
        {
            _pollPending = true;
            _signalPhase = Upd765DrivePhase.Idle;
            _signalDelay = 0;
        }
        if (!SignalsBusy) StartDueDrive();
    }

    private bool Ready(int unit) => (_statusPins(unit) & Upd765Constants.ReadyPin) != 0;
    private bool TrackZero(int unit) => (_statusPins(unit) & Upd765Constants.TrackZeroPin) != 0;

    private static int CheckedUnit(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, Upd765Constants.DriveCount);
        return unit;
    }
}
