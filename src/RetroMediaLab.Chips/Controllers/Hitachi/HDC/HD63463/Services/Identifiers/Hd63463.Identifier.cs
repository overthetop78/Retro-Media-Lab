using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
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
        if (length != C.IdentifierParameterLength || _parameters[C.CylinderParameter] != 0
            || _parameters[C.HeadParameter] != 0 || _parameters[C.IdentifierCountParameter] > C.MaximumTrackIdentifiers)
        { Finish(C.InvalidParameter); return; }
        if (!SelectDrive()) return;
        _cylinder = _tracks[_unit];
        _head = _parameters[C.PhysicalHeadParameter];
        _sector = 0;
        var image = Image!;
        _identifierTrackSectors = image.SectorSize == RecordBytes
            ? image.GetTrackSectors(_tracks[_unit], _parameters[C.PhysicalHeadParameter])
            : null;
        if (!CheckAddress()) return;
        _identifierSectors = _identifierTrackSectors?.Count
            ?? checked(image.SectorsPerTrack * image.SectorSize / RecordBytes);
        if (_identifierSectors <= 0) { Finish(C.DataError); return; }
        if (!TrackFitsRotation(_identifierSectors)) { Finish(C.Timeout); return; }
        _sector = _parameters[C.IdentifierOffsetParameter] % _identifierSectors;
        _remaining = _parameters[C.IdentifierCountParameter];
        _identifierIndex = _identifierDmaBytes = 0;
        if (_remaining == 0) { Finish(); return; }
        _phase = Phase.WaitingIdentifierIndex;
        StartSearchTimeout();
        _status |= C.Busy;
        _delay = TicksToIndex();
        UpdateInterrupt();
    }
}
