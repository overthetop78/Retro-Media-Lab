using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Functions.ErrorCode;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class FloppyControllerWriteChannel
{

    internal void SetClock(bool high)
    {
        if (_clock == high) return;
        _clock = high;
        if (!_gate) return;
        uint generation = _generation;
        if (!high)
        {
            _fallPending = true;
            _fallAt = _halfClocks + FloppyConstants.WriteSignalDelayHalfClocks;
            return;
        }
        if (_cells == 0)
        {
            if (!_queued)
            {
                WordRequested?.Invoke();
                if (generation != _generation) return;
            }
            if (!_gate || !_queued) return;
            LoadWord();
        }

        var position = --_cells;
        var data = (_word >> position & FloppyConstants.LowBit) != 0;
        if ((position & FloppyConstants.LowBit) == 0 && CrcEnabled) Crc = FloppyControllerCrc.AddBit(Crc, data);
        _wordComplete = _cells == 0;
        _pulseDistance = Math.Min(_pulseDistance + 1, FloppyConstants.PrecompensationLookaheadCells + 1);
        var preshift = SelectPrecompensation(data);
        if (generation != _generation) return;
        if (data) { _havePulse = true; _pulseDistance = 0; }
        SetPrecompensation(preshift);
        if (generation != _generation || !_gate) return;
        // Délai numérique nominal de 1/2 CLK : 62,5 ns à 8 MHz, dans
        // l'intervalle NEC tCD/tCWE 20..100 ns (valeurs doublées à 4 MHz).
        _outputBit = data;
        _outputAt = _halfClocks + FloppyConstants.WriteSignalDelayHalfClocks;
        _outputPending = true;
    }
}
