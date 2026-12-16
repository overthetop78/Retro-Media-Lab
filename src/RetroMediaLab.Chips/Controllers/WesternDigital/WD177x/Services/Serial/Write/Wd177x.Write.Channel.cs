using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xWriteChannel
{
    private uint _word;
    private bool _gate;
    private ulong _halfClocks;
    private int _remainingCells;
    private bool _previousData;
    private int _dataHistory;
    private bool _nextDataBit;
    private ulong _nextCell;
    private ulong _risingEdge;
    private ulong _fallingEdge;
    private ushort _crc = C.CrcInitial;

    internal bool DoubleDensity { get; set; } = true;
    internal bool PrecompensationEnabled { get; set; }
    internal bool Gate => _gate;
    internal bool WriteData { get; private set; }
    internal int RemainingCells => _remainingCells;
    internal bool CanLoad => _remainingCells == 0;
    internal ushort Crc => _crc;
    internal ulong HalfClocks => _halfClocks;
    internal event Action<ulong, bool>? WriteDataChanged;

    private int CellHalfClocks => (DoubleDensity ? C.MfmCellClocks : C.FmCellClocks) * C.HalfClocksPerClock;

    internal void Reset()
    {
        SetGate(false);
        _previousData = false;
        _dataHistory = 0;
        _nextDataBit = false;
        _crc = C.CrcInitial;
        _word = 0;
    }

    internal void SetGate(bool active)
    {
        if (_gate == active) return;
        _gate = active;
        if (active)
        {
            _previousData = false;
            _dataHistory = 0;
            return;
        }
        _remainingCells = 0;
        _word = 0;
        _fallingEdge = 0;
        _risingEdge = 0;
        SetWriteData(false);
    }
}
