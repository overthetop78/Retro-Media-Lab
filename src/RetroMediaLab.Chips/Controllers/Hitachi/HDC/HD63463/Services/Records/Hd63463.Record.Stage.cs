using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using Stage = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463RecordStage;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool AdvanceRecordStage()
    {
        switch (_recordStage)
        {
            case Stage.Preparing:
                if (_phase is Phase.Writing or Phase.Comparing)
                {
                    _writeReady = true;
                    if (DmaMode) SetDrq(DmaRequestPending);
                }
                ScheduleRecordSearch();
                return false;
            case Stage.Searching:
                _searchTimeout = 0;
                _recordStage = Stage.StartingData;
                _delay = TicksToByte(DataStartByte);
                return false;
            case Stage.StartingData:
                var reading = _phase == Phase.Reading;
                var writing = _phase is Phase.Writing or Phase.Comparing;
                if (DmaMode && !_recordDmaDone
                    && ((reading && _readyBuffers[_diskBuffer]) || (writing && !_readyBuffers[_diskBuffer])))
                {
                    _waitingForReadBuffer = reading;
                    ScheduleRecordSearch();
                    if (_speeds[_unit] == 0) _delay = _searchTimeout = 0;
                    return false;
                }
                _waitingForReadBuffer = _betweenRecords = false;
                _searchTimeout = 0;
                _recordStage = Stage.Data;
                ScheduleDataFragment();
                return false;
            case Stage.Data:
                return true;
            default:
                return false;
        }
    }
}
