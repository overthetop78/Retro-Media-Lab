using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
{
    private bool _faultReset;
    private bool _indexPin;
    private long _indexSkipClocks;
    private void SetFaultReset(bool high)
    {
        if (_faultReset == high) return;
        _faultReset = high;
        FaultResetChanged?.Invoke(high);
    }
    /// <summary>Index fourni par le lecteur ; aucun index ou temps de rotation synthétique.</summary>
    public void SetIndex(bool high)
    {
        var rising = high && !_indexPin;
        _indexPin = high;
        if (!rising || _resetAsserted || PowerClockStopped) return;
        _indexSkipClocks = _model == Upd765Model.Upd72065B
            ? Upd765Constants.CmosIndexSkipClocks : Upd765Constants.IndexSkipClocks;
        if (!Active) return;
        if (_serialPhase == Upd765SerialPhase.AwaitIndex)
        {
            _indexCount = 0;
            if (Formatting) BeginFormat();
            else _serialPhase = Upd765SerialPhase.SearchId;
            return;
        }
        if (Formatting && _serialPhase == Upd765SerialPhase.Format)
        {
            _record++;
            FinishData();
        }
        else if (_serialPhase is Upd765SerialPhase.SearchId or Upd765SerialPhase.Id or Upd765SerialPhase.SearchData)
        {
            if (++_indexCount < Upd765Constants.SearchRevolutions) return;
            if (_serialPhase == Upd765SerialPhase.SearchData) FinishData(Upd765Constants.MissingAddressMark, Upd765Constants.MissingDataMark);
            else FinishData((byte)(Upd765Constants.NoData | (_sawId ? 0 : Upd765Constants.MissingAddressMark)), _wrongCylinder);
        }
    }
    public void SetReadSignals(bool window, bool readData)
    {
        if (!_resetAsserted && !PowerClockStopped && Active && HeadLoaded && !_writer.Gate
            && !(_serialPhase == Upd765SerialPhase.SearchId && _indexSkipClocks > 0))
            _reader.SetInputs(window, readData);
    }
    public void SetWriteClock(bool high)
    {
        if (_resetAsserted || PowerClockStopped)
            return;

        bool rising = high && !_writeClockPin;

        _writeClockPin = high;

        if (!rising)
        {
            _writer.SetClock(high);
            return;
        }

        if (_syncGapCells > 0)
            _syncGapCells--;

        if (_writeGapCells <= 0)
        {
            _writer.SetClock(high);
            return;
        }

        _writeGapCells--;

        uint generation = _generation;

        _writer.SetClock(high);

        if (generation != _generation ||
            _resetAsserted)
        {
            return;
        }

        if (_writeGapCells == 0)
            _writer.SetGate(true);
    }
}
