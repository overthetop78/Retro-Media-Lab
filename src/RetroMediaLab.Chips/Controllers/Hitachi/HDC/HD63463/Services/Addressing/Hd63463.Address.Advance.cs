using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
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
            _parameters[Hd63463Constants.PhysicalHeadParameter]++;
        }
        if (_command == Command.ReadErroneousData)
        {
            _parameters[Hd63463Constants.PhysicalHeadParameter] = (byte)_head;
            BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(Hd63463Constants.ErroneousCountParameter), (ushort)_remaining);
        }
        else
        {
            _parameters[Hd63463Constants.HeadParameter] = (byte)_head;
            _parameters[Hd63463Constants.SectorParameter] = (byte)_sector;
            BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(Hd63463Constants.CountParameter), (ushort)_remaining);
        }
        _recordOffset = 0;
        _betweenRecords = true;
        _recordComplete = _remaining == 0;
        _activity = Math.Max(1, _clock / Hd63463Constants.MillisecondsPerSecond * Hd63463Constants.ActivityMilliseconds);
    }
}
