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

    public void Reset()
    {
        _resetGeneration++;
        ResetDriveSignals();
        Array.Clear(_seeking);
        Array.Clear(_recalibrating);
        Array.Clear(_delay);
        _interrupts.Clear();
        _busyMask = _seekingMask = 0;
        _specified = PollingEnabled = NonDma = false;
        _resetPolling = false;
        _resetReadyReports = 0;
        _pollClockUnits = PollPeriod - PollScanUnits;
        // NEC 5-5 : RESET ne modifie pas les paramètres SRT, HUT et HLT.
        for (var unit = 0; unit < FloppyConstants.DriveCount; unit++) _ready[unit] = Ready(unit);
        UpdateInterrupt();
    }

    /// <summary>NEC 5-5 : READY haut à la sortie de RESET produit INT dans une période de polling.</summary>
    public void ReleaseReset()
    {
        _resetPolling = _pollingEnabled = true;
        _resetReadyReports = FloppyConstants.AllDrivesMask;
        _pollClockUnits = PollPeriod - PollScanUnits;
    }
}
