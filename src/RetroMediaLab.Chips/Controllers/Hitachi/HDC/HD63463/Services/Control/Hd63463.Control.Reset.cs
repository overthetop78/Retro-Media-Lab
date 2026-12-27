using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public void Reset()
    {
        _status = _interruptMode = 0;
        _command = 0;
        _phase = Phase.Idle;
        _parameterRead = _parameterWrite = _buffer = _bufferOffset = 0;
        _unit = _cylinder = _head = _sector = _remaining = _delay = _activity = 0;
        _polling = _selected = _initialized = _testMode = false;
        _selectedImage = null;
        _timeoutClockPhase = 0;
        _identifierIndex = _identifierDmaBytes = _identifierSectors = 0;
        _formatDmaBytes = _formatRecordCount = 0;
        Array.Clear(_parameters);
        Array.Clear(_specification);
        Array.Clear(_specified);
        Array.Clear(_tracks);
        Array.Fill(_recordLengths, Hd63463Constants.MinimumRecordBytes);
        ResetRecord();
        ResetErrorCode();
        Array.Clear(_seekDelays);
        Array.Clear(_seekImages);
        _validUnits = _completedSeeks = 0;
        foreach (var buffer in _buffers) Array.Clear(buffer);
        _phase = Phase.Resetting;
        _status = Hd63463Constants.Busy;
        _delay = ControllerCycles(Hd63463Constants.ResetCycles);
        SetDrq(false);
        UpdateInterrupt();
    }
}
