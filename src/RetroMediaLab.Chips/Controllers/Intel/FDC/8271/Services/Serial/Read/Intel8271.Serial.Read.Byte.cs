using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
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
                if (_serialFieldOffset < Intel8271Constants.FormatIdSize)
                {
                    _serialHeader[_serialFieldOffset] = value;
                    if (_command == Intel8271Constants.ReadId && !SerialRequest(value)) return;
                }
                if (!SerialReading || ++_serialFieldOffset != Intel8271Constants.FormatIdSize + Intel8271Constants.CrcByteCount) return;
                if (_serialCrc != 0) { Complete(Intel8271Constants.IdCrc); return; }
                if (_command == Intel8271Constants.ReadId) { SerialNextSector(); return; }
                if (_serialHeader[0] != _parameters[0])
                {
                    if (_seekRetryCount == Intel8271Constants.MaximumTrackRetries) { Complete(Intel8271Constants.NotFound); return; }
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
                    _writeGapBits = Intel8271Constants.Gap2Bytes * Intel8271Constants.BitsPerByte;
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
                if (++_serialFieldOffset != Intel8271Constants.CrcByteCount) return;
                if (_serialCrc != 0 && !_serialSkipData) { Complete((byte)(Intel8271Constants.DataCrc | _deletedResult)); return; }
                if (_scanResult != 0 && _command is Intel8271Constants.ScanData or Intel8271Constants.ScanIncludingDeleted)
                    Complete((byte)(_scanResult | _deletedResult));
                else SerialNextSector();
                return;
        }
    }
}
