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
        for (var unit = 0; unit < Upd765Constants.DriveCount; unit++) _ready[unit] = Ready(unit);
        UpdateInterrupt();
    }

    /// <summary>NEC 5-5 : READY haut à la sortie de RESET produit INT dans une période de polling.</summary>
    public void ReleaseReset()
    {
        _resetPolling = _pollingEnabled = true;
        _resetReadyReports = Upd765Constants.AllDrivesMask;
        _pollClockUnits = PollPeriod - PollScanUnits;
    }
}
