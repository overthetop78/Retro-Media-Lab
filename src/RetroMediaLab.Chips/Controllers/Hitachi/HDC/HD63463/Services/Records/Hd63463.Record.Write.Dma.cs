using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void QueueWriteBuffer(bool done)
    {
        SetDrq(false);
        _readyBuffers[_buffer] = true;
        _hostChunksRemaining--;
        _buffer = (_buffer + 1) % Hd63463Constants.BufferCount;
        _bufferOffset = 0;
        if (done)
        {
            _recordDmaDone = true;
            _hostChunksRemaining = 0;
            SetDrq(false);
            if (_betweenRecords) { Finish(); return; }
        }
        else SetDrq(DmaRequestPending);
        if (_writeReady && _delay == 0) ScheduleRecordSearch();
    }
}
