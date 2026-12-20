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

    public bool TrySenseInterrupt(out byte status, out byte cylinder)
    {
        if (!_interrupts.TryDequeue(out var cause))
        {
            status = FloppyConstants.InvalidCommand;
            cylinder = 0;
            return false;
        }
        status = cause.Status;
        cylinder = cause.Cylinder;
        if ((status & FloppyConstants.SeekEnd) != 0) _busyMask &= unchecked((byte)~(1 << (status & FloppyConstants.UnitMask)));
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
