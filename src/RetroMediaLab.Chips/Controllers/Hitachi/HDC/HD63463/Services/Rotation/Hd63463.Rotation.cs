using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    // The spindle belongs to the drive: a controller RESET/Recall does not
    // restart it. Integer angular units retain fractional rotations across
    // Advance calls without iterating over individual magnetic bits.
    private readonly long[] _rotationPositions = new long[C.UnitCount];

    private readonly long[] _rotationRates = Enumerable.Repeat(
        (long)C.DefaultRotationsPerMinute * C.DefaultSpeedPercent, C.UnitCount).ToArray();

    private void AdvanceRotation(int ticks)
    {
        var period = RotationPeriod;

        for (var unit = 0; unit < C.UnitCount; unit++)
        {
            var rate = _rotationRates[unit];

            if (rate == 0 || _disk(unit) is null)
                continue;

            var position = _rotationPositions[unit];

            if (ticks <= (long.MaxValue - position) / rate)
            {
                position += ticks * rate;

                _rotationPositions[unit] =
                    position < period
                        ? position
                        : position % period;
            }
            else
            {
                _rotationPositions[unit] = (long)(
                    ((Int128)ticks * rate + position)
                    % period);
            }
        }
    }
}
