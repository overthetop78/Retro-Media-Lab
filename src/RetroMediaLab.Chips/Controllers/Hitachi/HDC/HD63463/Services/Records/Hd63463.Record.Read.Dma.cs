using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private ushort ReadRecordWord(bool done)
    {
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_buffers[_buffer].AsSpan(_bufferOffset));
        _bufferOffset += Hd63463Constants.ParameterWordBytes;
        if (_bufferOffset == Hd63463Constants.SectorBytes)
        {
            SetDrq(false);
            _readyBuffers[_buffer] = false;
            _buffer = (_buffer + 1) % Hd63463Constants.BufferCount;
            _bufferOffset = 0;
            if (_waitingForReadBuffer && _delay == 0) ScheduleRecordSearch();
        }
        if (done) StopReadDma();
        else if (_recordComplete && !HasBufferedData) Finish(_readFieldStatus);
        else SetDrq(_readyBuffers[_buffer]);
        return value;
    }

    private void StopReadDma()
    {
        _recordDmaDone = true;
        Array.Clear(_readyBuffers);
        SetDrq(false);
        // DONE ends the host transfer, not a DATA field still arriving from disk.
        if (_recordComplete || _betweenRecords) Finish(_readFieldStatus);
    }
}
