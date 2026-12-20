using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class Upd765ReadChannel
{

    internal void Reset()
    {
        unchecked { _resetGeneration++; }
        _windowKnown = _window = _readData = _pulse = _aligned = _previousData = false;
        _cells = _a1Run = _c2Run = 0;
        _history = 0;
    }
}
