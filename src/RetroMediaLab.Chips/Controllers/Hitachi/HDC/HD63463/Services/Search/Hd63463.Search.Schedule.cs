using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Stage = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463RecordStage;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void ScheduleRecordSearch()
    {
        if (!CheckAddress(requireIdentifier: false)) return;
        var image = Image!;
        _recordTrackSectors = image.SectorSize == RecordBytes
            ? image.GetTrackSectors(_tracks[_unit], _parameters[C.PhysicalHeadParameter])
            : null;
        var records = _recordTrackSectors?.Count
            ?? checked(image.SectorsPerTrack * image.SectorSize / RecordBytes);
        StartSearchTimeout();
        if (records == 0)
        {
            _recordStage = Stage.MissingIdentifier;
            _delay = 0;
            return;
        }
        if (!TrackFitsRotation(records)
            || (_command == Command.ReadErroneousData ? !IdentifierPresent : !LocateRecord(records)))
        {
            _recordStage = Stage.MissingIdentifier;
            _delay = 0;
            return;
        }
        if (_command == Command.ReadErroneousData)
        {
            var next = 0;
            for (var sector = 0; sector < records; sector++)
            {
                _physicalRecord = sector;
                if (ByteAngle(DataStartByte - C.AddressMarkBytes - C.DataMarkBytes) <= _rotationPositions[_unit]) continue;
                next = sector;
                break;
            }
            _sector = _physicalRecord = next;
            _recordStage = Stage.StartingData;
            _delay = TicksToByte(DataStartByte);
        }
        else
        {
            _recordStage = Stage.Searching;
            var start = Gap1Bytes + (long)_physicalRecord * RecordSpanBytes + SyncBytes;
            var end = start + C.AddressMarkBytes + C.IdentifierBytes + E.CrcBytes;
            var angle = (long)ByteAngle(end);
            if (ByteAngle(start) <= _rotationPositions[_unit]) angle += RotationPeriod;
            _delay = TicksToAngle(angle);
        }
    }
}
