using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    private Upd765Precompensation SelectPrecompensation(bool pulse)
    {
        if (!_doubleDensity || !pulse || !_havePulse) return Upd765Precompensation.Normal;
        var next = NextPulseDistance();
        if (next == 0) return Upd765Precompensation.Normal;
        // Modèle nominal MFM à un niveau : compenser l'asymétrie autour d'un
        // espacement court. NEC ne publie pas la table interne des motifs PS.
        if (_pulseDistance == Upd765Constants.PrecompensationCloseCells && next > Upd765Constants.PrecompensationCloseCells)
            return Upd765Precompensation.Early;
        if (_pulseDistance > Upd765Constants.PrecompensationCloseCells && next == Upd765Constants.PrecompensationCloseCells)
            return Upd765Precompensation.Late;
        return Upd765Precompensation.Normal;
    }

    private int NextPulseDistance()
    {
        ushort? preview = null;
        for (var distance = 1; distance <= Upd765Constants.PrecompensationLookaheadCells; distance++)
        {
            if (distance <= _cells)
            {
                if ((_word >> (_cells - distance) & Upd765Constants.LowBit) != 0) return distance;
                continue;
            }
            if (!preview.HasValue)
            {
                var next = _queued ? (_queuedValue, _queuedKind) : PreviewNextWord?.Invoke();
                if (!next.HasValue) return 0;
                var previous = _previousData;
                preview = EncodeWord(next.Value.Item1, next.Value.Item2, ref previous);
            }
            var position = Upd765Constants.EncodedCellsPerByte - (distance - _cells);
            if ((preview.Value >> position & Upd765Constants.LowBit) != 0) return distance;
        }
        return Upd765Constants.PrecompensationLookaheadCells + 1;
    }

    private void SetPrecompensation(Upd765Precompensation value)
    {
        if (Precompensation == value) return;
        Precompensation = value;
        PrecompensationChanged?.Invoke(_halfClocks, value);
    }
}
