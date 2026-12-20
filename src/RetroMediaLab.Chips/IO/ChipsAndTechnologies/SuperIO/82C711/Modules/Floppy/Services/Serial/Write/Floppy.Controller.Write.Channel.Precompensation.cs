using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class FloppyControllerWriteChannel
{

    private FloppyControllerPrecompensation SelectPrecompensation(bool pulse)
    {
        if (!_doubleDensity || !pulse || !_havePulse) return FloppyControllerPrecompensation.Normal;
        var next = NextPulseDistance();
        if (next == 0) return FloppyControllerPrecompensation.Normal;
        // Modèle nominal MFM à un niveau : compenser l'asymétrie autour d'un
        // espacement court. NEC ne publie pas la table interne des motifs PS.
        if (_pulseDistance == FloppyConstants.PrecompensationCloseCells && next > FloppyConstants.PrecompensationCloseCells)
            return FloppyControllerPrecompensation.Early;
        if (_pulseDistance > FloppyConstants.PrecompensationCloseCells && next == FloppyConstants.PrecompensationCloseCells)
            return FloppyControllerPrecompensation.Late;
        return FloppyControllerPrecompensation.Normal;
    }

    private int NextPulseDistance()
    {
        ushort? preview = null;
        for (var distance = 1; distance <= FloppyConstants.PrecompensationLookaheadCells; distance++)
        {
            if (distance <= _cells)
            {
                if ((_word >> (_cells - distance) & FloppyConstants.LowBit) != 0) return distance;
                continue;
            }
            if (!preview.HasValue)
            {
                var next = _queued ? (_queuedValue, _queuedKind) : PreviewNextWord?.Invoke();
                if (!next.HasValue) return 0;
                var previous = _previousData;
                preview = EncodeWord(next.Value.Item1, next.Value.Item2, ref previous);
            }
            var position = FloppyConstants.EncodedCellsPerByte - (distance - _cells);
            if ((preview.Value >> position & FloppyConstants.LowBit) != 0) return distance;
        }
        return FloppyConstants.PrecompensationLookaheadCells + 1;
    }

    private void SetPrecompensation(FloppyControllerPrecompensation value)
    {
        if (Precompensation == value) return;
        Precompensation = value;
        PrecompensationChanged?.Invoke(_halfClocks, value);
    }
}
