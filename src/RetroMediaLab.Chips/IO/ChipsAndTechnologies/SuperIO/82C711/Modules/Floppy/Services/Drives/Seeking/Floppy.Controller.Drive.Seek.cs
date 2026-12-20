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

    public bool Seek(byte unitHead, byte cylinder) => Begin(unitHead, cylinder, recalibrate: false);

    public bool Recalibrate(byte unit) => Begin((byte)(unit & FloppyConstants.UnitMask), 0, recalibrate: true);

    private bool Begin(byte unitHead, byte cylinder, bool recalibrate)
    {
        var unit = unitHead & FloppyConstants.UnitMask;
        if ((_busyMask & (1 << unit)) != 0) return false;
        _busyMask |= (byte)(1 << unit);
        _heads[unit] = (byte)(unitHead & FloppyConstants.HeadMask);
        _targets[unit] = cylinder;
        _recalibrating[unit] = recalibrate;
        if (recalibrate) _cylinders[unit] = 0;
        _remaining[unit] = recalibrate ? _recalibrationLimit : Math.Abs(cylinder - _cylinders[unit]);
        _seeking[unit] = true;
        _seekingMask |= (byte)(1 << unit);
        _delay[unit] = _stepUnits;
        var generation = _resetGeneration;
        var pins = _statusPins(unit);
        if (_resetGeneration != generation) return false;
        _ready[unit] = (pins & FloppyConstants.ReadyPin) != 0;
        if (!_ready[unit]) Complete(unit, FloppyConstants.Abnormal | FloppyConstants.NotReady);
        else if ((pins & FloppyConstants.FaultPin) != 0) Complete(unit, FloppyConstants.Abnormal | FloppyConstants.EquipmentCheck);
        else if (recalibrate && (pins & FloppyConstants.TrackZeroPin) != 0)
        {
            _cylinders[unit] = 0;
            Complete(unit);
        }
        else if (!recalibrate && _remaining[unit] == 0) Complete(unit);
        return true;
    }
}
