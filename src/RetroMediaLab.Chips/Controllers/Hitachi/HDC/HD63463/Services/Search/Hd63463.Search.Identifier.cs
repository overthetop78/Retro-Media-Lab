using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    /// <summary>Compare les adresses logiques des ID de la piste sélectionnée, sans déplacer les têtes.</summary>
    private bool LocateRecord(IDiskSectors image)
    {
        var unit = _unit;
        var track = _tracks[unit];
        var physicalHead = _parameters[Hd63463Constants.PhysicalHeadParameter];

        if (track >= image.Cylinders ||
            physicalHead >= image.Heads ||
            _sector >= _sectors[unit])
        {
            return false;
        }

        if (image.SectorSize != RecordBytes)
        {
            _physicalRecord = _sector;
            return IsIdentifierPresent(image);
        }

        var trackSectors = _recordTrackSectors!;

        var position = _rotationPositions[unit];
        var recordSpan = RecordSpanBytes;
        var gap = Gap1Bytes + SyncBytes;

        // First ID whose address mark has not passed the head yet.
        var low = 0;
        var high = trackSectors.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (ByteAngle(gap + (long)middle * recordSpan) <= position)
                low = middle + 1;
            else
                high = middle;
        }
        var first = low == trackSectors.Count ? 0 : low;
        for (var examined = 0; examined < trackSectors.Count; examined++)
        {
            var record = first + examined;
            if (record >= trackSectors.Count) record -= trackSectors.Count;
            var identifier = ReadSector(image, trackSectors[record]);
            if (identifier.HeaderIntegrityValid == false)
                continue;
            if (identifier.Cylinder != _cylinder ||
                identifier.Head != _head ||
                identifier.Number != _sector)
                continue;

            _physicalRecord = record;
            return true;
        }
        return false;
    }
}