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

    public void Specify(byte rates, byte load)
    {
        _stepUnits = (long)(Upd765Constants.StepRateUnits - (rates >> Upd765Constants.StepRateShift)) * Upd765Constants.StepRateClocksPerUnit * _boardClock;
        var unload = rates & Upd765Constants.HeadUnloadMask;
        HeadUnloadTicks = ClockTicks((unload == 0 ? Upd765Constants.HeadUnloadUnits : unload) * Upd765Constants.HeadUnloadMillisecondsPerUnit);
        var headLoad = load >> Upd765Constants.HeadLoadShift;
        HeadLoadTicks = ClockTicks((headLoad == 0 ? Upd765Constants.HeadLoadUnits : headLoad) * Upd765Constants.HeadLoadMillisecondsPerUnit);
        NonDma = (load & Upd765Constants.NonDma) != 0;
        _specified = PollingEnabled = true;
    }
}
