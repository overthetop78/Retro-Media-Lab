using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private IReadOnlyList<long>? _identifierTrackSectors;
    private int _identifierIndex;

    private int _identifierDmaBytes;

    private int _identifierSectors;

    private void BeginIdentifierRead(int length)
    {
        if (length != Hd63463Constants.IdentifierParameterLength || _parameters[Hd63463Constants.CylinderParameter] != 0
            || _parameters[Hd63463Constants.HeadParameter] != 0 || _parameters[Hd63463Constants.IdentifierCountParameter] > Hd63463Constants.MaximumTrackIdentifiers)
        { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!SelectDrive()) return;
        _cylinder = _tracks[_unit];
        _head = _parameters[Hd63463Constants.PhysicalHeadParameter];
        _sector = 0;
        var image = Image!;
        _identifierTrackSectors = image.SectorSize == RecordBytes
            ? image.GetTrackSectors(_tracks[_unit], _parameters[Hd63463Constants.PhysicalHeadParameter])
            : null;
        if (!CheckAddress()) return;
        var records = _identifierTrackSectors?.Count
            ?? (long)image.SectorsPerTrack * image.SectorSize / RecordBytes;
        if (records <= 0) { Finish(Hd63463Constants.DataError); return; }
        if (records > int.MaxValue || !TrackFitsRotation((int)records)) { Finish(Hd63463Constants.Timeout); return; }
        _identifierSectors = (int)records;
        _sector = _parameters[Hd63463Constants.IdentifierOffsetParameter] % _identifierSectors;
        _remaining = _parameters[Hd63463Constants.IdentifierCountParameter];
        _identifierIndex = _identifierDmaBytes = 0;
        if (_remaining == 0) { Finish(); return; }
        _phase = Phase.WaitingIdentifierIndex;
        StartSearchTimeout();
        _status |= Hd63463Constants.Busy;
        _delay = TicksToIndex();
        UpdateInterrupt();
    }
}
