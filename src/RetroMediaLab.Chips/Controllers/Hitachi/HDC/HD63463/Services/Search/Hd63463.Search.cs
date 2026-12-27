using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private IReadOnlyList<long>? _recordTrackSectors;
    private int _physicalRecord;

    private int _searchTimeout;

    private long _timeoutClockPhase;

    private bool IsIdentifierPresent(IDiskSectors image) => _head == _parameters[Hd63463Constants.PhysicalHeadParameter]
        && _head < image.Heads && _cylinder < image.Cylinders
        && _tracks[_unit] == _cylinder && _sector < (_identifierTrackSectors?.Count ?? _sectors[_unit])
        && _sector < (_identifierTrackSectors?.Count ?? (long)image.SectorsPerTrack * image.SectorSize / RecordBytes);
}
