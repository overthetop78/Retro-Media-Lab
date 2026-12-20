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

    private void Complete(int unit, byte errors = 0)
    {
        _seeking[unit] = false;
        _seekingMask &= unchecked((byte)~(1 << unit));
        _delay[unit] = 0;
        _interrupts.Enqueue(((byte)(unit | _heads[unit] | Upd765Constants.SeekEnd | errors), _cylinders[unit]));
        UpdateInterrupt();
    }
}
