using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private static bool IsAddressMark(byte value) =>
        value is Intel8271Constants.IdAddressMark or Intel8271Constants.IndexAddressMark or Intel8271Constants.NormalDataMark or Intel8271Constants.DeletedDataMark;

    private void SerialAddressMark(byte mark)
    {
        if (_serialPhase is SerialPhase.SearchId or SerialPhase.SearchData && mark == Intel8271Constants.IdAddressMark)
        {
            _serialPhase = SerialPhase.Header;
            _serialFieldOffset = 0;
            _serialCrc = CrcByte(Intel8271Constants.CrcInitial, mark);
            return;
        }
        if (_serialPhase == SerialPhase.SearchData && mark is Intel8271Constants.NormalDataMark or Intel8271Constants.DeletedDataMark)
        {
            var deleted = mark == Intel8271Constants.DeletedDataMark;
            if (deleted) _deletedResult = Intel8271Constants.DeletedDataFound;
            _serialSkipData = deleted && _command is Intel8271Constants.ReadSingle or Intel8271Constants.ReadMultiple or Intel8271Constants.ScanData;
            _serialPhase = SerialPhase.Data;
            _serialPayloadOffset = 0;
            _serialCrc = CrcByte(Intel8271Constants.CrcInitial, mark);
            SetPhase(_command switch
            {
                Intel8271Constants.VerifySingle or Intel8271Constants.VerifyMultiple => Phase.Verify,
                Intel8271Constants.ScanData or Intel8271Constants.ScanIncludingDeleted => Phase.Scan,
                _ => Phase.Read
            });
            if (_phase == Phase.Scan) { _offset = 0; ResetScanSector(); }
            return;
        }
        SearchSerial(_serialPhase);
    }
}
