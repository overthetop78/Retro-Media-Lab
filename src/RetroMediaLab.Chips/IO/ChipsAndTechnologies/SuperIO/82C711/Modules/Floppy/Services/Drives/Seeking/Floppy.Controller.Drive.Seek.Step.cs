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

    private void StepDrive(int unit)
    {
        var resetGeneration = _resetGeneration;
        var pins = _statusPins(unit);
        if (resetGeneration != _resetGeneration) return;
        if ((pins & FloppyConstants.ReadyPin) == 0) { Complete(unit, FloppyConstants.Abnormal | FloppyConstants.NotReady); return; }
        if ((pins & FloppyConstants.FaultPin) != 0) { Complete(unit, FloppyConstants.Abnormal | FloppyConstants.EquipmentCheck); return; }
        var direction = _recalibrating[unit] || _targets[unit] < _cylinders[unit]
            ? FloppyConstants.TowardCylinderZero : FloppyConstants.AwayFromCylinderZero;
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
            Complete(unit, _recalibrating[unit] ? (byte)(FloppyConstants.Abnormal | FloppyConstants.EquipmentCheck) : (byte)0);
        else _delay[unit] = _stepUnits;
    }
}
