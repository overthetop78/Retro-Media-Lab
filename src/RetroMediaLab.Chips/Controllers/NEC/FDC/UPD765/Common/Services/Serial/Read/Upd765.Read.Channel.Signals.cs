using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class Upd765ReadChannel
{

    internal void SetInputs(bool window, bool readData)
    {
        if (_windowKnown && window != _window)
        {
            uint generation = _resetGeneration;

            ShiftCell(_pulse);

            if (generation != _resetGeneration)
                return;

            _pulse = false;
        }

        _windowKnown = true;
        _window = window;

        if (readData && !_readData)
            _pulse = true;

        _readData = readData;
    }
}
