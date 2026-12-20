using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int TicksToAngle(long angle)
    {
        var rate = _rotationRates[_unit];

        if (rate == 0)
            return 1;

        var distance = angle -
            _rotationPositions[_unit];

        if (distance <= 0)
            distance += RotationPeriod;

        if (distance <= 0)
            return 1;

        var ticks = Math.DivRem(
            distance, rate, out var remainder);

        if (remainder != 0)
            ticks++;

        return (int)Math.Clamp(
            ticks, 1L, int.MaxValue);
    }

    private int TicksToIndex() => TicksToAngle(0);

    private int TicksToByte(long bytes) => TicksToAngle((long)ByteAngle(bytes));

    private int ByteTransferTicks(int bytes)
    {
        var speed = _speeds[_unit];

        if (speed == 0)
            return 1;

        var numerator = (long)bytes * _clock;
        var denominator = (long)Hd63463Constants.ByteAngleDivisor * speed;

        var ticks = Math.DivRem(
            numerator, denominator, out var remainder);

        if (remainder > 0)
            ticks++;

        return (int)Math.Clamp(
            ticks, 1L, int.MaxValue);
    }

    private void ScheduleIdentifier()
    {
        var end = Gap1Bytes + (long)_sector * RecordSpanBytes + SyncBytes
            + Hd63463Constants.AddressMarkBytes + Hd63463Constants.IdentifierBytes + Hd63463ErrorCodeConstants.CrcBytes;
        _delay = TicksToByte(end);
    }

    private void ScheduleDataFragment()
    {
        var end = DataStartByte + _recordOffset + Hd63463Constants.SectorBytes;
        if (_recordOffset + Hd63463Constants.SectorBytes == RecordBytes) end += ErrorCodeBytes + PadBytes;
        _delay = TicksToByte(end);
    }
}
