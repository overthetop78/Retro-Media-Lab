using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public void Reset()
    {
        _generation++;
        ResetBus();
        ResetPower();
        _phase = Upd765Phase.Idle;
        _serialPhase = Upd765SerialPhase.Idle;
        _writePhase = Upd765WritePhase.Idle;
        _delay = 0;
        _unit = _head = 0;
        _mfmOutput = _drivePreparationWaiting = false;
        _parameterCount = _expected = _resultCount = _resultOffset = 0;
        _terminalCount = _tcPin = _resultInterrupt = _request = _stickyDrq = _dmaSuppressed = _dmaAcknowledged = false;
        _hostDataReady = false;
        _offset = _hostOffset = _length = _hostLength = 0;
        _writeGapCells = _syncGapCells = 0;
        _indexSkipClocks = 0;
        _reader.Reset();
        _writer.Reset();
        SetFaultReset(false);
        Array.Clear(_loaded);
        Array.Clear(_unload);
        _drives.Reset();
        DataRequestChanged?.Invoke(false);
        UpdateInterrupt();
    }
}
