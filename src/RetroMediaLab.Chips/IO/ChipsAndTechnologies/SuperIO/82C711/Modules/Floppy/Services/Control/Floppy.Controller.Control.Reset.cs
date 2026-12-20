using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{

    public void Reset()
    {
        _generation++;
        ResetBus();
        ResetPower();
        _phase = FloppyControllerPhase.Idle;
        _serialPhase = FloppyControllerSerialPhase.Idle;
        _writePhase = FloppyControllerWritePhase.Idle;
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
