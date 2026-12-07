using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void AdvanceDiskRecord()
    {
        _remaining--;
        if (++_sector >= _sectors[_unit])
        {
            _sector = 0;
            _head++;
            _parameters[C.PhysicalHeadParameter]++;
        }
        if (_command == Command.ReadErroneousData)
        {
            _parameters[C.PhysicalHeadParameter] = (byte)_head;
            BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(C.ErroneousCountParameter), (ushort)_remaining);
        }
        else
        {
            _parameters[C.HeadParameter] = (byte)_head;
            _parameters[C.SectorParameter] = (byte)_sector;
            BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(C.CountParameter), (ushort)_remaining);
        }
        _recordOffset = 0;
        _betweenRecords = true;
        _recordComplete = _remaining == 0;
        _activity = Math.Max(1, _clock / C.MillisecondsPerSecond * C.ActivityMilliseconds);
    }
}
