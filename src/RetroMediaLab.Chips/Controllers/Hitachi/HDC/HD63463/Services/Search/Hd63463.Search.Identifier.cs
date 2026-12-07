using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    /// <summary>Compare les adresses logiques des ID de la piste sélectionnée, sans déplacer les têtes.</summary>
    private bool LocateRecord(int records)
    {
        var image = Image!;
        var unit = _unit;
        var track = _tracks[unit];
        var physicalHead = _parameters[C.PhysicalHeadParameter];

        if (track >= image.Cylinders ||
            physicalHead >= image.Heads ||
            _sector >= _sectors[unit])
        {
            return false;
        }

        if (image.SectorSize != RecordBytes)
        {
            _physicalRecord = _sector;
            return IdentifierPresent;
        }

        var trackSectors = _recordTrackSectors!;

        var position = _rotationPositions[unit];
        var period = RotationPeriod;
        var recordSpan = RecordSpanBytes;
        var gap = Gap1Bytes + SyncBytes;

        var found = false;
        var soonest = long.MaxValue;

        for (var record = 0;
             record < trackSectors.Count;
             record++)
        {
            var identifier = ReadSector(
                image, trackSectors[record]);

            if (identifier.Cylinder != _cylinder ||
                identifier.Head != _head ||
                identifier.Number != _sector)
            {
                continue;
            }

            var start = gap + (long)record * recordSpan;

            var end = start +
                C.AddressMarkBytes +
                C.IdentifierBytes +
                E.CrcBytes;

            var angle = (long)ByteAngle(end);

            if (ByteAngle(start) <= position)
                angle += period;

            var distance = angle - position;

            if (distance >= soonest)
                continue;

            soonest = distance;
            _physicalRecord = record;
            found = true;
        }

        return found;
    }
}
