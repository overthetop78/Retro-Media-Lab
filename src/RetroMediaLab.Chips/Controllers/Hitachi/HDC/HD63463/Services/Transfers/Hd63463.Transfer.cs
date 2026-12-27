using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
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
        if (length != (physicalRead ? Hd63463Constants.ErroneousParameterLength : Hd63463Constants.TransferParameterLength))
        { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!SelectDrive()) return;
        if (!physicalRead && RecordBytes != Hd63463Constants.MinimumRecordBytes
            && (_specification[Hd63463Constants.OperationModeParameter] & Hd63463Constants.AutomaticCorrection) != 0)
        { Finish(Hd63463Constants.InvalidParameter); return; }
        if (physicalRead)
        {
            _cylinder = _tracks[_unit];
            _head = _parameters[Hd63463Constants.PhysicalHeadParameter];
            _sector = 0; // RED selects the next physical DATA field after command preparation.
            _remaining = ParameterWord(Hd63463Constants.ErroneousCountParameter);
        }
        else
        {
            _cylinder = ParameterWord(Hd63463Constants.CylinderParameter);
            _head = _parameters[Hd63463Constants.HeadParameter];
            _sector = _parameters[Hd63463Constants.SectorParameter];
            _remaining = ParameterWord(Hd63463Constants.CountParameter);
        }
        _phase = _command switch
        {
            Command.WriteData => Phase.Writing,
            Command.CompareData => Phase.Comparing,
            Command.CheckData => Phase.Checking,
            _ => Phase.Reading
        };
        if (!CheckAddress(requireIdentifier: false)) return;
        if (_phase == Phase.Writing && Image!.IsReadOnly) { Finish(Hd63463Constants.WriteProtected); return; }
        _buffer = _bufferOffset = 0;
        ResetRecord();
        ResetErrorCode();
        _hostChunksRemaining = _remaining * (RecordBytes / Hd63463Constants.BufferBytes);
        if (_remaining == 0) { Finish(); return; }
        BeginRecordCommand();
    }

    public bool Writing => _phase is Phase.Writing or Phase.Formatting or Phase.ReceivingFormatIdentifiers;

    private static bool MediaFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException;
}
