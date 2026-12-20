using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void WriteRecordEvent()
    {
        if (DmaMode && !_recordDmaDone && !_readyBuffers[_diskBuffer])
        {
            Finish(Hd63463Constants.DataOverrun);
            return;
        }
        _betweenRecords = false;
        if (!StoreOrCompareFragment(_diskBuffer)) return;
        _readyBuffers[_diskBuffer] = false;
        _diskBuffer = (_diskBuffer + 1) % Hd63463Constants.BufferCount;
        _recordOffset += Hd63463Constants.SectorBytes;
        if (_recordOffset == RecordBytes)
        {
            RecordAccessCompleted();
            AdvanceDiskRecord();
            if (_recordComplete || _recordDmaDone) { Finish(); return; }
            ScheduleRecordSearch();
        }
        else ScheduleDataFragment();
        if (!DmaMode) _buffer = _diskBuffer;
        else SetDrq(DmaRequestPending);
    }
}
