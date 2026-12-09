using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private static bool IsAddressMark(byte value) =>
        value is C.IdAddressMark or C.IndexAddressMark or C.NormalDataMark or C.DeletedDataMark;

    private void SerialAddressMark(byte mark)
    {
        if (_serialPhase is SerialPhase.SearchId or SerialPhase.SearchData && mark == C.IdAddressMark)
        {
            _serialPhase = SerialPhase.Header;
            _serialFieldOffset = 0;
            _serialCrc = CrcByte(C.CrcInitial, mark);
            return;
        }
        if (_serialPhase == SerialPhase.SearchData && mark is C.NormalDataMark or C.DeletedDataMark)
        {
            var deleted = mark == C.DeletedDataMark;
            if (deleted) _deletedResult = C.DeletedDataFound;
            _serialSkipData = deleted && _command is C.ReadSingle or C.ReadMultiple or C.ScanData;
            _serialPhase = SerialPhase.Data;
            _serialPayloadOffset = 0;
            _serialCrc = CrcByte(C.CrcInitial, mark);
            SetPhase(_command switch
            {
                C.VerifySingle or C.VerifyMultiple => Phase.Verify,
                C.ScanData or C.ScanIncludingDeleted => Phase.Scan,
                _ => Phase.Read
            });
            if (_phase == Phase.Scan) { _buffer = new byte[_sectorSize]; ResetScanSector(); }
            return;
        }
        SearchSerial(_serialPhase);
    }
}
