using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.IO;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _remaining;

    private void BeginTransfer(int length)
    {
        var physicalRead = _command == Command.ReadErroneousData;
        if (length != (physicalRead ? C.ErroneousParameterLength : C.TransferParameterLength))
        { Finish(C.InvalidParameter); return; }
        if (!SelectDrive()) return;
        if (physicalRead)
        {
            _cylinder = _tracks[_unit];
            _head = _parameters[C.PhysicalHeadParameter];
            _sector = 0; // RED selects the next physical DATA field after command preparation.
            _remaining = ParameterWord(C.ErroneousCountParameter);
        }
        else
        {
            _cylinder = ParameterWord(C.CylinderParameter);
            _head = _parameters[C.HeadParameter];
            _sector = _parameters[C.SectorParameter];
            _remaining = ParameterWord(C.CountParameter);
        }
        _phase = _command switch
        {
            Command.WriteData => Phase.Writing,
            Command.CompareData => Phase.Comparing,
            Command.CheckData => Phase.Checking,
            _ => Phase.Reading
        };
        if (!CheckAddress(requireIdentifier: false)) return;
        if (_phase == Phase.Writing && Image!.IsReadOnly) { Finish(C.WriteProtected); return; }
        _buffer = _bufferOffset = 0;
        ResetRecord();
        ResetErrorCode();
        _hostChunksRemaining = _remaining * (RecordBytes / C.SectorBytes);
        if (_remaining == 0) { Finish(); return; }
        BeginRecordCommand();
    }

    public bool Writing => _phase is Phase.Writing or Phase.Formatting or Phase.ReceivingFormatIdentifiers;

    private static bool MediaFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException;
}
