using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _formatDmaBytes;

    private int _formatRecordCount;

    private void BeginFormat(int length)
    {
        if (length != C.FormatParameterLength
            || (_specification[C.OperationModeParameter] & C.NonMfmSt506Mode) != 0)
        { Finish(C.InvalidParameter); return; }
        if (!SelectDrive()) return;
        _cylinder = _tracks[_unit];
        _head = _parameters[C.PhysicalHeadParameter];
        _sector = 0;
        _remaining = ParameterWord(C.FormatCountParameter);
        if (_remaining > C.MaximumTrackIdentifiers) { Finish(C.InvalidParameter); return; }
        if (!CheckAddress()) return;
        if (Image!.IsReadOnly) { Finish(C.WriteProtected); return; }
        if (_remaining == 0) { Finish(); return; }
        // A flat sector image cannot preserve a changed number of IDs or an
        // arbitrary physical/logical ID layout. Never silently discard them.
        var records = (long)Image.SectorsPerTrack * Image.SectorSize / RecordBytes;
        if (_remaining != records || _remaining != _sectors[_unit]) { Finish(C.DataError); return; }
        _formatRecordCount = _remaining;
        if (!TrackFitsRotation(_formatRecordCount)) { Finish(C.DataError); return; }
        _formatDmaBytes = 0;
        _buffer = _bufferOffset = 0;
        ResetRecord();
        ResetErrorCode();
        _phase = Phase.ReceivingFormatIdentifiers;
        BeginDelay();
    }
}
