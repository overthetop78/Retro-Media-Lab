using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int TicksToAngle(long angle)
    {
        if (_speeds[_unit] == 0) return 1;
        var distance = angle - _rotationPositions[_unit];
        if (distance <= 0) distance += RotationPeriod;
        var rate = (Int128)_rotationsPerMinute[_unit] * _speeds[_unit];
        return (int)Int128.Clamp(((Int128)distance + rate - 1) / rate, 1, int.MaxValue);
    }

    private int TicksToIndex() => TicksToAngle(0);

    private int TicksToByte(long bytes) => TicksToAngle((long)ByteAngle(bytes));

    private int ByteTransferTicks(int bytes)
    {
        if (_speeds[_unit] == 0) return 1;
        var numerator = (Int128)bytes * C.ByteBits * _clock * C.DefaultSpeedPercent;
        var denominator = (Int128)C.DataBitsPerSecond * _speeds[_unit];
        return (int)Int128.Clamp((numerator + denominator - 1) / denominator, 1, int.MaxValue);
    }

    private void ScheduleIdentifier()
    {
        var end = Gap1Bytes + (long)_sector * RecordSpanBytes + SyncBytes
            + C.AddressMarkBytes + C.IdentifierBytes + E.CrcBytes;
        _delay = TicksToByte(end);
    }

    private void ScheduleDataFragment()
    {
        var end = DataStartByte + _recordOffset + C.SectorBytes;
        if (_recordOffset + C.SectorBytes == RecordBytes) end += ErrorCodeBytes + PadBytes;
        _delay = TicksToByte(end);
    }
}
