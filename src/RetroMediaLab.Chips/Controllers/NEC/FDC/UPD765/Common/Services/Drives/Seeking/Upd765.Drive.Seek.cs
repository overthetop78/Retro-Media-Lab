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

    public bool Seek(byte unitHead, byte cylinder) => Begin(unitHead, cylinder, recalibrate: false);

    public bool Recalibrate(byte unit) => Begin((byte)(unit & Upd765Constants.UnitMask), 0, recalibrate: true);

    private bool Begin(byte unitHead, byte cylinder, bool recalibrate)
    {
        var unit = unitHead & Upd765Constants.UnitMask;
        if ((_busyMask & (1 << unit)) != 0) return false;
        _busyMask |= (byte)(1 << unit);
        _heads[unit] = (byte)(unitHead & Upd765Constants.HeadMask);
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
        _ready[unit] = (pins & Upd765Constants.ReadyPin) != 0;
        if (!_ready[unit]) Complete(unit, Upd765Constants.Abnormal | Upd765Constants.NotReady);
        else if ((pins & Upd765Constants.FaultPin) != 0) Complete(unit, Upd765Constants.Abnormal | Upd765Constants.EquipmentCheck);
        else if (recalibrate && (pins & Upd765Constants.TrackZeroPin) != 0)
        {
            _cylinders[unit] = 0;
            Complete(unit);
        }
        else if (!recalibrate && _remaining[unit] == 0) Complete(unit);
        return true;
    }
}
