using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    private void Result(ReadOnlySpan<byte> bytes, bool interrupt = false)
    {
        bytes.CopyTo(_results);
        _resultCount = bytes.Length;
        _resultOffset = 0;
        _phase = FloppyControllerPhase.Result;
        _serialPhase = FloppyControllerSerialPhase.Idle;
        _delay = 0;
        _resultInterrupt = interrupt;
        SetRequest(false);
    }
}
