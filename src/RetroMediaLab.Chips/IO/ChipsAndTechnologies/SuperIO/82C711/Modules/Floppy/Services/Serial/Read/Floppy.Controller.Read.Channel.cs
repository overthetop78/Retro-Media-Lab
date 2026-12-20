using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class FloppyControllerReadChannel
{
    private uint _resetGeneration;
    private bool _doubleDensity;
    private bool _windowKnown;
    private bool _window;
    private bool _readData;
    private bool _pulse;
    private bool _aligned;
    private bool _previousData;
    private int _cells;
    private int _a1Run;
    private int _c2Run;
    private uint _history;

    internal event Action<byte, FloppyControllerReadWordKind, bool>? ByteReceived;

    internal bool DoubleDensity
    {
        get => _doubleDensity;
        set
        {
            if (_doubleDensity == value) return;
            _doubleDensity = value;
            Reset();
        }
    }
}
