using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    public byte ReadMainStatus()
    {
        if (_resetAsserted) return 0;
        var status = _drives.BusyMask;
        if (_phase != FloppyControllerPhase.Idle) status |= FloppyConstants.ControllerBusy;
        if (_phase == FloppyControllerPhase.Idle || _phase is FloppyControllerPhase.Command or FloppyControllerPhase.Result && _delay == 0)
            status |= FloppyConstants.RequestForMaster;
        if (_phase == FloppyControllerPhase.Result) status |= FloppyConstants.DataToHost;
        if (Active && _drives.NonDma) status |= FloppyConstants.NonDmaExecution;
        if (_phase == FloppyControllerPhase.Reading) status |= FloppyConstants.DataToHost;
        if (_phase is FloppyControllerPhase.Reading or FloppyControllerPhase.Writing && _request && _drives.NonDma)
            status |= FloppyConstants.RequestForMaster;
        return status;
    }
}
