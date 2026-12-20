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

    public bool TrySenseInterrupt(out byte status, out byte cylinder)
    {
        if (!_interrupts.TryDequeue(out var cause))
        {
            status = Upd765Constants.InvalidCommand;
            cylinder = 0;
            return false;
        }
        status = cause.Status;
        cylinder = cause.Cylinder;
        if ((status & Upd765Constants.SeekEnd) != 0) _busyMask &= unchecked((byte)~(1 << (status & Upd765Constants.UnitMask)));
        UpdateInterrupt();
        return true;
    }

    private void UpdateInterrupt()
    {
        var irq = _interrupts.Count != 0;
        if (_irq == irq) return;
        _irq = irq;
        InterruptChanged?.Invoke(irq);
    }
}
