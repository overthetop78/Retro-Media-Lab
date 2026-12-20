using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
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
        _indexSkipClocks = _model == FloppyControllerModel.Upd72065B
            ? FloppyConstants.CmosIndexSkipClocks : FloppyConstants.IndexSkipClocks;
        if (!Active) return;
        if (_serialPhase == FloppyControllerSerialPhase.AwaitIndex)
        {
            _indexCount = 0;
            if (Formatting) BeginFormat();
            else _serialPhase = FloppyControllerSerialPhase.SearchId;
            return;
        }
        if (Formatting && _serialPhase == FloppyControllerSerialPhase.Format)
        {
            _record++;
            FinishData();
        }
        else if (_serialPhase is FloppyControllerSerialPhase.SearchId or FloppyControllerSerialPhase.Id or FloppyControllerSerialPhase.SearchData)
        {
            if (++_indexCount < FloppyConstants.SearchRevolutions) return;
            if (_serialPhase == FloppyControllerSerialPhase.SearchData) FinishData(FloppyConstants.MissingAddressMark, FloppyConstants.MissingDataMark);
            else FinishData((byte)(FloppyConstants.NoData | (_sawId ? 0 : FloppyConstants.MissingAddressMark)), _wrongCylinder);
        }
    }
    public void SetReadSignals(bool window, bool readData)
    {
        if (!_resetAsserted && !PowerClockStopped && Active && HeadLoaded && !_writer.Gate
            && !(_serialPhase == FloppyControllerSerialPhase.SearchId && _indexSkipClocks > 0))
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
