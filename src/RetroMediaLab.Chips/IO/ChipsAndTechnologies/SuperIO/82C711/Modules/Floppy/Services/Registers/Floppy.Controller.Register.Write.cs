using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    public void WriteFifo(byte value)
    {
        if (_resetAsserted || PowerClockStopped) return;
        if (_phase == FloppyControllerPhase.Writing && _drives.NonDma) { ConsumeWrite(value); return; }
        if (_phase is not (FloppyControllerPhase.Idle or FloppyControllerPhase.Command) || _delay != 0) return;
        if (_phase == FloppyControllerPhase.Idle)
        {
            var generation = _generation;
            // SIS only consumes a queued cause; it does not take the drive interface.
            if ((FloppyControllerCommand)(value & FloppyConstants.CommandMask) != FloppyControllerCommand.SenseInterrupt)
                _drives.PollingEnabled = false;
            if (_generation != generation || _resetAsserted) return;
            _parameterCount = 0;
            _command = (FloppyControllerCommand)(value & FloppyConstants.CommandMask);
            _expected = CommandLength(_command);
            _resultInterrupt = false;
        }
        _parameters[_parameterCount++] = value;
        _phase = FloppyControllerPhase.Command;
        _delay = _registerTicks;
        UpdateInterrupt();
    }
}
