using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class Upd765ReadChannel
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

    internal event Action<byte, Upd765ReadWordKind, bool>? ByteReceived;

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
