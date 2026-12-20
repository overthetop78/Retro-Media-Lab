using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class FloppyControllerReadChannel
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
