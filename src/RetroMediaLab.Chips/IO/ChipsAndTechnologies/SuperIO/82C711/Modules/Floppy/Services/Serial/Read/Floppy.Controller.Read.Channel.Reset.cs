using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class FloppyControllerReadChannel
{

    internal void Reset()
    {
        unchecked { _resetGeneration++; }
        _windowKnown = _window = _readData = _pulse = _aligned = _previousData = false;
        _cells = _a1Run = _c2Run = 0;
        _history = 0;
    }
}
