using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _formatDmaBytes;

    private int _formatRecordCount;

    private void BeginFormat(int length)
    {
        if (length != Hd63463Constants.FormatParameterLength
            || (_specification[Hd63463Constants.OperationModeParameter] & Hd63463Constants.NonMfmSt506Mode) != 0)
        { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!SelectDrive()) return;
        _cylinder = _tracks[_unit];
        _head = _parameters[Hd63463Constants.PhysicalHeadParameter];
        _sector = 0;
        _remaining = ParameterWord(Hd63463Constants.FormatCountParameter);
        if (_remaining > Hd63463Constants.MaximumTrackIdentifiers) { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!CheckAddress()) return;
        var image = Image!;
        if (image.IsReadOnly) { Finish(Hd63463Constants.WriteProtected); return; }
        if (_remaining == 0) { Finish(); return; }
        // This sector contract writes payload bytes only; it cannot change
        // the number or recorded layout of IDs through these operations.
        var records = (long)image.SectorsPerTrack * image.SectorSize / RecordBytes;
        if (_remaining != records || _remaining != _sectors[_unit]) { Finish(Hd63463Constants.DataError); return; }
        _formatRecordCount = _remaining;
        if (!TrackFitsRotation(_formatRecordCount)) { Finish(Hd63463Constants.DataError); return; }
        _formatDmaBytes = 0;
        _buffer = _bufferOffset = 0;
        ResetRecord();
        ResetErrorCode();
        _phase = Phase.ReceivingFormatIdentifiers;
        BeginDelay();
    }
}
