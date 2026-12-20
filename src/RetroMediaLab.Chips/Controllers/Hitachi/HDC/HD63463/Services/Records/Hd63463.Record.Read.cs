using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void ReadRecordFragment()
    {
        var buffered = _phase == Phase.Reading;
        var dma = buffered && DmaMode && !_recordDmaDone;
        if (dma && _readyBuffers[_diskBuffer])
        {
            Finish(Hd63463Constants.DataOverrun);
            return;
        }
        _waitingForReadBuffer = _betweenRecords = false;
        if (!LoadFragment(_diskBuffer, buffered)) return;
        if (dma) _readyBuffers[_diskBuffer] = true;
        _diskBuffer = (_diskBuffer + 1) % Hd63463Constants.BufferCount;
        _recordOffset += Hd63463Constants.SectorBytes;
        if (_recordOffset == RecordBytes)
        {
            RecordAccessCompleted();
            // An abnormal DATA field remains the current CHS in the result.
            // Its payload (corrected automatically or left for CKE) still drains
            // through DMA before the command reports its abnormal completion.
            if (_readFieldStatus != 0) _recordComplete = true;
            else AdvanceDiskRecord();
            if (_recordDmaDone || (_recordComplete && (!dma || !HasBufferedData)))
            { Finish(_readFieldStatus); return; }
            if (!_recordComplete) ScheduleRecordSearch();
        }
        else ScheduleDataFragment();
        if (!dma) _buffer = _diskBuffer;
        else SetDrq(_readyBuffers[_buffer]);
    }
}
