using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _sector;
    private int _remaining;
    private int _sectorSize;

    private void SerialIndexPulse()
    {
        if (!SerialReading) return;
        if (_serialPhase == SerialPhase.WaitFormatIndex) { BeginFormatAtIndex(); return; }
        if (_serialPhase == SerialPhase.Writing) { FormatEndIndex(); return; }
        if (_serialPhase == SerialPhase.WaitIndex)
        {
            _serialPhase = SerialPhase.SearchId;
            _serialIndexCount = 0;
        }
        else if (_serialPhase is SerialPhase.SearchId or SerialPhase.SearchData && ++_serialIndexCount >= Intel8271Constants.SectorSearchIndexLimit) Complete(Intel8271Constants.NotFound);
    }

    private void SearchSerial(SerialPhase phase)
    {
        _serialPhase = phase;
        _inSync = false;
        _serialBits = _serialZeroBits = 0;
        _serialSyncArmed = false;
        _separatorSynchronized = false;
        _readFullCellRun = 0;
    }

    private void SerialNextSector()
    {
        if (--_remaining == 0) { Complete(_deletedResult); return; }
        var step = _command is Intel8271Constants.ScanData or Intel8271Constants.ScanIncludingDeleted ? _parameters[3] & Intel8271Constants.ScanStepMask : 1;
        _sector = (_sector + step) & byte.MaxValue;
        _serialIndexCount = 0;
        SearchSerial(SerialPhase.SearchId);
    }
}
