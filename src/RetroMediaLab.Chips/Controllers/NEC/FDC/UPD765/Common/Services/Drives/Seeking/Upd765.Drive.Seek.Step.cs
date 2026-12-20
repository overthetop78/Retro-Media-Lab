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

    private void StepDrive(int unit)
    {
        var resetGeneration = _resetGeneration;
        var pins = _statusPins(unit);
        if (resetGeneration != _resetGeneration) return;
        if ((pins & Upd765Constants.ReadyPin) == 0) { Complete(unit, Upd765Constants.Abnormal | Upd765Constants.NotReady); return; }
        if ((pins & Upd765Constants.FaultPin) != 0) { Complete(unit, Upd765Constants.Abnormal | Upd765Constants.EquipmentCheck); return; }
        var direction = _recalibrating[unit] || _targets[unit] < _cylinders[unit]
            ? Upd765Constants.TowardCylinderZero : Upd765Constants.AwayFromCylinderZero;
        _step(unit, direction);
        if (resetGeneration != _resetGeneration) return;
        if (!_recalibrating[unit]) _cylinders[unit] = (byte)(_cylinders[unit] + direction);
        _remaining[unit]--;
        var zero = _recalibrating[unit] && TrackZero(unit);
        if (resetGeneration != _resetGeneration) return;
        if (zero)
        {
            _cylinders[unit] = 0;
            Complete(unit);
        }
        else if (_remaining[unit] == 0)
            Complete(unit, _recalibrating[unit] ? (byte)(Upd765Constants.Abnormal | Upd765Constants.EquipmentCheck) : (byte)0);
        else _delay[unit] = _stepUnits;
    }
}
