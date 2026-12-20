using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{
    private uint _generation;
    private bool _doubleDensity;
    private bool _clock;
    private bool _gate;
    private bool _previousData;
    private bool _queued;
    private byte _queuedValue;
    private Upd765WriteWordKind _queuedKind;
    private ushort _word;
    private int _cells;
    private bool _wordComplete;
    private bool _outputPending;
    private bool _outputBit;
    private ulong _outputAt;
    private bool _fallPending;
    private ulong _fallAt;
    private ulong _halfClocks;
    private int _pulseDistance;
    private bool _havePulse;

    internal event Action? WordRequested;
    internal event Action? WordCompleted;
    internal event Action<ulong, bool>? WriteDataChanged;
    internal event Action<ulong, bool>? WriteEnableChanged;
    internal event Action<ulong, Upd765Precompensation>? PrecompensationChanged;
    internal Func<(byte Value, Upd765WriteWordKind Kind)?>? PreviewNextWord { get; set; }
    internal Upd765Precompensation Precompensation { get; private set; }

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

    internal bool Gate => _gate;
    internal bool WriteEnable { get; private set; }
    internal bool WriteData { get; private set; }
    internal bool CrcEnabled { get; set; } = true;
    internal ushort Crc { get; private set; } = Upd765Constants.CrcInitial;
    internal ulong HalfClocks => _halfClocks;
}
