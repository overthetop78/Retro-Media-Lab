using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private long RotationPeriod => (long)_clock * C.SecondsPerMinute * C.DefaultSpeedPercent;

    private Int128 ByteAngle(long bytes) => (Int128)bytes * C.ByteBits * _clock
        * _rotationsPerMinute[_unit] * C.DefaultSpeedPercent / C.DataBitsPerSecond;

    private bool TrackFitsRotation(int records) =>
        ByteAngle(Gap1Bytes + (long)records * RecordSpanBytes) < RotationPeriod;
}
