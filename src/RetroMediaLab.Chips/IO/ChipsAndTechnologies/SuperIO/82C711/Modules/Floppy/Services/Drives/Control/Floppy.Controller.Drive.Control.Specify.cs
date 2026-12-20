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

    public void Specify(byte rates, byte load)
    {
        _stepUnits = (long)(FloppyConstants.StepRateUnits - (rates >> FloppyConstants.StepRateShift)) * FloppyConstants.StepRateClocksPerUnit * _boardClock;
        var unload = rates & FloppyConstants.HeadUnloadMask;
        HeadUnloadTicks = ClockTicks((unload == 0 ? FloppyConstants.HeadUnloadUnits : unload) * FloppyConstants.HeadUnloadMillisecondsPerUnit);
        var headLoad = load >> FloppyConstants.HeadLoadShift;
        HeadLoadTicks = ClockTicks((headLoad == 0 ? FloppyConstants.HeadLoadUnits : headLoad) * FloppyConstants.HeadLoadMillisecondsPerUnit);
        NonDma = (load & FloppyConstants.NonDma) != 0;
        _specified = PollingEnabled = true;
    }
}
