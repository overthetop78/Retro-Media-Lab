using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    public byte ReadFifo()
    {
        if (_resetAsserted || PowerClockStopped) return FloppyConstants.OpenBus;
        if (_phase == FloppyControllerPhase.Result && _delay == 0)
        {
            _resultInterrupt = false;
            var result = _results[_resultOffset++];
            if (_resultOffset == _resultCount)
            {
                _phase = FloppyControllerPhase.Idle;
                _drives.PollingEnabled = true;
            }
            else _delay = _registerTicks;
            UpdateInterrupt();
            return result;
        }
        return _drives.NonDma ? ConsumeRead() : FloppyConstants.OpenBus;
    }
}
