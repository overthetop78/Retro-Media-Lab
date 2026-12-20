using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xReadChannel
{
    private bool _doubleDensity = true;
    private bool _previousReadData;
    private bool _sampling;
    private bool _pulse;
    private bool _aligned;
    private bool _previousDataBit;
    private int _sampleCountdown;
    private int _wordBits;
    private int _a1Run;
    private int _c2Run;
    private ushort _shift;
    private uint _history;

    internal event Action<byte, Wd177xReadWordKind, bool>? ByteReceived;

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

    private int CellClocks => _doubleDensity ? Wd177xConstants.MfmCellClocks : Wd177xConstants.FmCellClocks;

    internal void Reset(bool readTrack = false)
    {
        _previousReadData = false;
        _sampling = false;
        _pulse = false;
        _aligned = readTrack;
        _previousDataBit = false;
        _sampleCountdown = 0;
        _wordBits = 0;
        _a1Run = 0;
        _c2Run = 0;
        _shift = 0;
        _history = 0;
    }
}
