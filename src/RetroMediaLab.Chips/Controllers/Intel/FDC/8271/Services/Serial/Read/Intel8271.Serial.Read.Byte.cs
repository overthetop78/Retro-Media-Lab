using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void SerialByte(byte value)
    {
        _serialCrc = CrcByte(_serialCrc, value);
        switch (_serialPhase)
        {
            case SerialPhase.Header:
                if (_serialFieldOffset < C.FormatIdSize)
                {
                    _serialHeader[_serialFieldOffset] = value;
                    if (_command == C.ReadId && !SerialRequest(value)) return;
                }
                if (!SerialReading || ++_serialFieldOffset != C.FormatIdSize + C.CrcByteCount) return;
                if (_serialCrc != 0) { Complete(C.IdCrc); return; }
                if (_command == C.ReadId) { SerialNextSector(); return; }
                if (_serialHeader[0] != _parameters[0])
                {
                    if (_seekRetryCount == C.MaximumTrackRetries) { Complete(C.NotFound); return; }
                    _seekRetryCount++;
                    StopSerialRead();
                    BeginPositioning();
                    return;
                }
                if (_serialHeader[2] != _sector ||
                    _serialHeader[3] != SizeCode(_sectorSize))
                {
                    SearchSerial(SerialPhase.SearchId);
                    return;
                }
                if (IsWriteCommand)
                {
                    _writeGapBits = C.Gap2Bytes * C.BitsPerByte;
                    _serialPhase = SerialPhase.WriteGap;
                    _inSync = false;
                }
                else SearchSerial(SerialPhase.SearchData);
                return;
            case SerialPhase.Data:
            {
                if (!_serialSkipData && _phase != Phase.Verify)
                {
                    if (_phase == Phase.Scan)
                    {
                        _offset = _serialPayloadOffset;

                        if (!SerialRequest(value))
                            return;
                    }
                    else if (_phase != Phase.ScanTail)
                    {
                        if (!SerialRequest(value))
                            return;
                    }
                }

                if (++_serialPayloadOffset == _sectorSize)
                {
                    _serialPhase = SerialPhase.DataCrc;
                    _serialFieldOffset = 0;
                }

                return;
            }
            case SerialPhase.DataCrc:
                if (++_serialFieldOffset != C.CrcByteCount) return;
                if (_serialCrc != 0 && !_serialSkipData) { Complete((byte)(C.DataCrc | _deletedResult)); return; }
                if (_scanResult != 0 && _command is C.ScanData or C.ScanIncludingDeleted)
                    Complete((byte)(_scanResult | _deletedResult));
                else SerialNextSector();
                return;
        }
    }
}
