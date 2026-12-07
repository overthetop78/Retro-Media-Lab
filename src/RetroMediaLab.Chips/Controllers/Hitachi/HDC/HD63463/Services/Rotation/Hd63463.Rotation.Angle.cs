using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private long RotationPeriod => (long)_clock * C.SecondsPerMinute * C.DefaultSpeedPercent;

    private Int128 ByteAngle(long bytes)
    {
        var factor = (long)_clock *
            _rotationsPerMinute[_unit];

        if (bytes >= 0 &&
            bytes <= long.MaxValue / factor)
        {
            return bytes * factor / C.ByteAngleDivisor;
        }

        return (Int128)bytes * factor /
            C.ByteAngleDivisor;
    }

    private bool TrackFitsRotation(int records) =>
        ByteAngle(Gap1Bytes + (long)records * RecordSpanBytes) < RotationPeriod;
}
