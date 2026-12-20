using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    public byte ReadDma()
    {
        if (_resetAsserted ||
            PowerClockStopped ||
            _drives.NonDma)
        {
            return FloppyConstants.OpenBus;
        }

        uint generation = _generation;

        AcknowledgeDma();

        if (generation != _generation ||
            _resetAsserted)
        {
            return FloppyConstants.OpenBus;
        }

        return _phase == FloppyControllerPhase.Result
            ? ReadFifo()
            : ConsumeRead();
    }
}
