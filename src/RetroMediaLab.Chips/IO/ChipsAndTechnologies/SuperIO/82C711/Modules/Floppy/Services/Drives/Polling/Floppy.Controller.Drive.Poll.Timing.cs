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
    private bool Polling => PollingEnabled && (_resetPolling || _specified);
    private long PollPeriod => (long)_boardClock * FloppyConstants.ReadyPollClocks;
    private long PollTicks => Math.Max(1, (_pollClockUnits + _controllerClock - 1) / _controllerClock);
}
