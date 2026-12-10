using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 drive-control section: physical STEP requests, PCN and interrupt causes.</summary>
/// <remarks>The board supplies ST3 input pins and applies STEP to its drives. In particular,
/// resetting the controller does not magically move a physical drive to cylinder zero.</remarks>
public sealed partial class Upd765DriveControl
    : IUpd765DriveControl
{

    public void Specify(byte rates, byte load)
    {
        _stepUnits = (long)(C.StepRateUnits - (rates >> C.StepRateShift)) * C.StepRateClocksPerUnit * _boardClock;
        var unload = rates & C.HeadUnloadMask;
        HeadUnloadTicks = ClockTicks((unload == 0 ? C.HeadUnloadUnits : unload) * C.HeadUnloadMillisecondsPerUnit);
        var headLoad = load >> C.HeadLoadShift;
        HeadLoadTicks = ClockTicks((headLoad == 0 ? C.HeadLoadUnits : headLoad) * C.HeadLoadMillisecondsPerUnit);
        NonDma = (load & C.NonDma) != 0;
        _specified = PollingEnabled = true;
    }
}
