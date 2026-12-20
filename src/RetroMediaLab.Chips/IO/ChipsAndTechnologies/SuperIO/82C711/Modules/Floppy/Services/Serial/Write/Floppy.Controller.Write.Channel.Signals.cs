using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class FloppyControllerWriteChannel
{

    internal void SetGate(bool active)
    {
        if (active)
        {
            if (!_gate) unchecked { _generation++; }
            _gate = true;
            return;
        }

        uint generation = _generation;
        bool oldEnable = WriteEnable, oldData = WriteData;
        var oldPrecompensation = Precompensation;
        _gate = false;
        _cells = 0;
        _queued = _wordComplete = _outputPending = _fallPending = false;
        _previousData = _havePulse = false;
        _pulseDistance = 0;
        Precompensation = FloppyControllerPrecompensation.Normal;
        WriteEnable = WriteData = false;

        if (oldPrecompensation != FloppyControllerPrecompensation.Normal)
        {
            PrecompensationChanged?.Invoke(_halfClocks, FloppyControllerPrecompensation.Normal);
            if (generation != _generation) return;
        }
        if (oldEnable)
        {
            WriteEnableChanged?.Invoke(_halfClocks, false);
            if (generation != _generation) return;
        }
        if (oldData) WriteDataChanged?.Invoke(_halfClocks, false);
    }

    private void SetWriteData(bool active)
    {
        if (WriteData == active) return;
        WriteData = active;
        WriteDataChanged?.Invoke(_halfClocks, active);
    }

    private void SetWriteEnable(bool active)
    {
        if (WriteEnable == active) return;
        WriteEnable = active;
        WriteEnableChanged?.Invoke(_halfClocks, active);
    }
}
